using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// The card editor: everything about one card on a single page, with the card itself beside it. On
// phones the eye button switches between both.
public sealed class CardEditorScreen : MenuScreen
{
    private const string PreviewClass = "ed-body--preview";
    private const int MostUses = 20;

    private readonly CardEditorSetup _setup;
    private readonly EditorSheet _sheet;
    private readonly Label _name;
    private readonly Label _saved;
    private readonly Button _undo;
    private readonly Button _redo;
    private readonly VisualElement _body;
    private readonly ScrollView _form;
    private readonly ScrollView _preview;

    private CardDraft _draft;
    private PictureEditor _picture;
    private BlockEditor _blocks;
    private IVisualElementScheduledItem _clock;

    public CardDraft Draft => _draft;
    private CardData Card => _draft.Data;

    public CardEditorScreen(VisualElement root, CardEditorSetup setup, EditorSheet sheet) : base(root, "card-editor-screen")
    {
        _setup = setup;
        _sheet = sheet;
        _name = root.Q<Label>("card-editor-name");
        _saved = root.Q<Label>("card-editor-saved");
        _undo = root.Q<Button>("card-editor-undo-button");
        _redo = root.Q<Button>("card-editor-redo-button");
        _body = root.Q("card-editor-body");
        _form = root.Q<ScrollView>("card-editor-form");
        _preview = root.Q<ScrollView>("card-editor-preview");
        BindClick(root.Q<Button>("card-editor-back-button"), GoBack);
        BindClick(_undo, () => _draft.Undo());
        BindClick(_redo, () => _draft.Redo());
        BindClick(root.Q<Button>("card-editor-eye-button"), () => _body.ToggleInClassList(PreviewClass));
        BindClick(root.Q<Button>("card-editor-trial-button"), AskForTrial);
        Bind(() => { }, Close);
    }

    public void Refresh(CustomCard card)
    {
        Close();
        _draft = new CardDraft(_setup.Store, _setup.Pictures, card);
        _draft.OnTouched += ShowState;
        _draft.OnSettled += ShowCard;
        _draft.OnReplaced += RefreshPage;
        _picture = new PictureEditor(_draft, _sheet, _setup.Pictures.GetOriginal, RefreshPage);
        _blocks = new BlockEditor(_draft, _sheet, new FieldEditor(_draft, _sheet));
        _clock = Screen.schedule.Execute(_draft.Update).Every(100);
        _body.RemoveFromClassList(PreviewClass);
        _form.scrollOffset = Vector2.zero;
        RefreshPage();
        ShowCard();
    }

    public override void SetActive(bool isActive)
    {
        base.SetActive(isActive);
        if (!isActive)
            Close();
    }

    private void Close()
    {
        if (_draft == null)
            return;
        _clock.Pause();
        _sheet.CloseAll();
        _draft.Dispose();
        _draft = null;
    }

    private void RefreshPage()
    {
        if (_draft == null)
            return;
        _form.Clear();
        BuildBasics(EditorParts.Panel(_form, Texts.Get("Karte")));
        BuildPicture(EditorParts.Panel(_form, Texts.Get("Bild")));
        _blocks.AddList(EditorParts.Panel(_form, Texts.Get("Wirkungen"), Texts.Get("Sie gelten von oben nach unten.")), Card.effects, Texts.Get("Wirkung"), RefreshPage);
        BuildText(EditorParts.Panel(_form, Texts.Get("Text")));
        BuildPrint(EditorParts.Panel(_form, Texts.Get("Ausdrucken"), Texts.Get("Ein Blatt A4 mit Vorder- und Rückseite. Der QR-Code gehört nur zu dieser Karte.")));
        ShowState();
    }

    private void Change(Action action, bool isRebuilt = false)
    {
        action();
        _draft.Touch();
        if (isRebuilt)
            RefreshPage();
    }

    private void BuildBasics(VisualElement panel)
    {
        EditorParts.Input(EditorParts.Row(panel, Texts.Get("Name")), Card.cardName, false, text => Change(() => Card.cardName = text), 28).name = "card-name-input";
        EditorParts.Options(panel, Texts.Get("Art"), new[] { Texts.Get("Beute"), Texts.Get("Gegenstand") }, Card.isItem ? 1 : 0, chosen => Change(() => SetItem(chosen == 1), true));
        if (!Card.isItem)
        {
            EditorParts.Number(panel, Texts.Get("Sterne"), Card.lootStars, 1, HeroGroup.MaxRank, true, stars => Change(() => Card.lootStars = (int)stars));
            EditorParts.Options(panel, Texts.Get("Nach dem Spielen"), new[] { Texts.Get("Auf den Ablagestapel"), Texts.Get("Aus dem Kampf") }, Card.leavesFight ? 1 : 0, chosen => Change(() => Card.leavesFight = chosen == 1));
            return;
        }
        EditorParts.Options(panel, Texts.Get("Einsätze im Kampf"), new[] { Texts.Get("Beliebig viele"), Texts.Get("Begrenzt") }, Card.usesPerHero > 0 ? 1 : 0, chosen => Change(() => Card.usesPerHero = chosen, true));
        if (Card.usesPerHero > 0)
            EditorParts.Number(panel, Texts.Get("Einsätze je Held"), Card.usesPerHero, 1, MostUses, true, uses => Change(() => Card.usesPerHero = (int)uses));
        EditorParts.Choice(panel, Texts.Get("Wer darf ihn benutzen?"), GetHeroName(Card.heroType), () => _sheet.Pick(Texts.Get("Wer darf ihn benutzen?"), Enum.GetValues(typeof(HeroType)).Cast<HeroType>().Select(hero => new EditorChoice
        {
            Text = GetHeroName(hero), IsChosen = hero == Card.heroType, OnChosen = () => Change(() => Card.heroType = hero, true)
        }).ToList()));
        EditorParts.Text(panel, "ed-hint", Texts.Get("Gegenstände liegen im Kampf in einem eigenen Reiter. Ihr nehmt sie im Schnellen Spiel mit oder legt in eurer Kampagne fest, ab wann es sie gibt."));
    }

    private static string GetHeroName(HeroType hero) => hero == HeroType.All ? Texts.Get("Alle Helden") : Texts.Format($"Nur {GameText.GetName(hero)}");

    // The stars of loot are the rank from which a group owns the item.
    private void SetItem(bool isItem)
    {
        if (isItem == Card.isItem)
            return;
        Card.isItem = isItem;
        if (isItem)
        {
            Card.fromRank = Card.lootStars;
            Card.lootStars = 0;
            Card.leavesFight = false;
        }
        else
        {
            Card.lootStars = Mathf.Clamp(Card.fromRank, 1, HeroGroup.MaxRank);
            Card.fromRank = 0;
            Card.usesPerHero = 0;
            Card.heroType = HeroType.All;
        }
    }

    private void BuildPicture(VisualElement panel)
    {
        CustomCard card = _draft.Card;
        bool isEmpty = card.Picture.file.Length == 0 && card.Picture.template.Length == 0;
        VisualElement buttons = _picture.Add(panel, new PictureSlot
        {
            Picture = isEmpty ? null : card.Picture,
            Hint = isEmpty ? Texts.Get("Noch kein Bild. Am besten passt eins im Querformat.") : Texts.Get("Zeigt eine Zeichnung des Spiels."),
            Frames = new[] { (card.Picture.wide, CardPictures.Size, Texts.Get("Auf der Karte")) },
            OnUploaded = bytes => card.Picture = new BossPicture { file = _draft.AddPicture(bytes) },
            OnRemoved = () => card.Picture = new BossPicture()
        });
        EditorParts.Button(buttons, Texts.Get("Zeichnung aus dem Spiel"), "ed-button", () => GameCards.Pick(_sheet, _setup.Cards, Array.Empty<CardData>(), chosen =>
            Change(() => card.Picture = new BossPicture { template = chosen.name }, true)), "pick-drawing-button");
    }

    private void BuildText(VisualElement panel)
    {
        EditorParts.Options(panel, Texts.Get("Text auf der Karte"), new[] { Texts.Get("Aus den Wirkungen"), Texts.Get("Eigener Text") }, _draft.Card.HasOwnText ? 1 : 0, chosen => Change(() => _draft.Card.HasOwnText = chosen == 1, true));
        if (_draft.Card.HasOwnText)
            EditorParts.Input(panel, Card.description, true, text => Change(() => Card.description = text)).name = "card-text-input";
        else
            EditorParts.Text(panel, "ed-hint", Texts.Get("Der Text ändert sich von selbst mit den Wirkungen."));
    }

    private void BuildPrint(VisualElement panel)
    {
        Button button = null;
        button = EditorParts.Button(panel, Texts.Get("Als PDF herunterladen"), "ed-button", () =>
        {
            CustomCard card = _draft.Card;
            _draft.Settle();
            button.SetEnabled(false);
            _setup.Printer.Print(card.Data, _ => _setup.Pictures.CreateForPrint(card), pdf =>
            {
                FileSaver.SavePdf(card.Data.cardName, pdf);
                button.SetEnabled(true);
            });
        }, "print-card-button");
        button.style.alignSelf = Align.FlexStart;
    }

    private void ShowState()
    {
        _name.text = string.IsNullOrWhiteSpace(Card.cardName) ? Texts.Get("Ohne Namen") : Card.cardName;
        _saved.text = _draft.IsSaved ? Texts.Get("Gespeichert") : Texts.Get("Speichert …");
        _undo.SetEnabled(_draft.CanUndo);
        _redo.SetEnabled(_draft.CanRedo);
    }

    private void ShowCard()
    {
        if (_draft == null)
            return;
        ShowState();
        _preview.Clear();
        _preview.Add(new CardView(Card, null, "card--large") { name = "card-preview" });
        EditorParts.Text(_preview, "ed-hint", Card.isItem ? Texts.Get("Im Kampf") : Texts.Get("Auf der Hand"));
        _preview.Add(new CardView(Card, null, "card--hand"));
    }

    private void GoBack()
    {
        if (_body.ClassListContains(PreviewClass))
            _body.RemoveFromClassList(PreviewClass);
        else
            _setup.OnBack();
    }

    private void AskForTrial()
    {
        List<string> problems = CardCheck.Run(Card);
        if (problems.Count > 0)
        {
            _sheet.Message(Texts.Get("Noch nicht bereit"), string.Join("\n", problems));
            return;
        }
        _sheet.Pick(Texts.Get("Gegen welchen Boss?"), _setup.GetBosses().Select(boss => new EditorChoice
        {
            Text = boss.bossName,
            Detail = Texts.Format($"Rang {boss.rank}, {boss.maxHP} Leben"),
            Group = CustomBoss.IsCustom(boss) ? Texts.Get("Meine Bosse") : Texts.Get("Bosse des Spiels"),
            Art = "art-skull",
            Picture = boss.banner,
            OnChosen = () =>
            {
                CustomCard card = _draft.Card;
                _draft.Settle();
                _setup.OnTrial(card, boss);
            }
        }).ToList());
    }
}
