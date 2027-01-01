using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// The cards the players made, and the ways to a new one.
public sealed class MyCardsScreen : MenuScreen
{
    private readonly CardEditorSetup _setup;
    private readonly EditorSheet _sheet;
    private readonly Action<CustomCard> _onEdit;
    private readonly Label _hint;
    private readonly VisualElement _list;

    public MyCardsScreen(VisualElement root, CardEditorSetup setup, EditorSheet sheet, Action onBack, Action<CustomCard> onEdit) : base(root, "my-cards-screen")
    {
        _setup = setup;
        _sheet = sheet;
        _onEdit = onEdit;
        _hint = root.Q<Label>("my-cards-hint");
        _list = root.Q("my-cards-list");
        BindClick(root.Q<Button>("my-cards-back-button"), onBack);
        BindClick(root.Q<Button>("new-card-button"), OpenNew);
    }

    public void Refresh()
    {
        List<CustomCard> cards = _setup.Store.Cards.ToList();
        _hint.text = cards.Count == 0 ? Texts.Get("Hier entstehen eure eigenen Beutekarten und Gegenstände.") : Texts.Get("Tippt auf eine Karte, um sie zu bearbeiten.");
        _hint.text += Texts.Get(" Spielen könnt ihr sie im Probekampf und als Beute eurer Kampagnen.");
        if (_setup.Store.Unreadable > 0)
            _hint.text += Texts.Format($" {_setup.Store.Unreadable} gespeicherte Karten kann diese Version nicht lesen.");
        _list.Clear();
        foreach (CustomCard card in cards)
            _list.Add(CreateEntry(card));
    }

    private VisualElement CreateEntry(CustomCard card)
    {
        _setup.Pictures.Apply(card);
        VisualElement entry = EditorParts.Box("my-card");
        entry.Add(new CardView(card.Data, () => _onEdit(card)) { name = "my-card" });
        VisualElement buttons = EditorParts.Box("my-card-buttons", entry);
        EditorParts.Icon(buttons, "art-icon-copy", () =>
        {
            _setup.Store.Copy(card);
            Refresh();
        }, "my-card-copy");
        EditorParts.Icon(buttons, "art-trash", () => _sheet.Ask(Texts.Get("Karte löschen?"), Texts.Format($"„{card.Data.cardName}“ ist danach für immer weg.") + MyBossesScreen.DescribeUse(_setup.FindCampaigns(card.Data.name)), Texts.Get("Löschen"), () =>
        {
            _setup.Store.Delete(card);
            Refresh();
        }), "my-card-delete");
        return entry;
    }

    private void OpenNew() => _sheet.Pick(Texts.Get("Neue Karte"), new List<EditorChoice>
    {
        new EditorChoice { Text = Texts.Get("Leer anfangen"), Detail = Texts.Get("Ein einfacher Angriff. Alles andere baust du selbst."), Art = "art-effect-special", OnChosen = () => _onEdit(_setup.Store.Add(CreateEmpty())) },
        new EditorChoice { Text = Texts.Get("Karte als Vorlage"), Detail = Texts.Get("Eine Kopie einer bisherigen Karte, die du umbauen kannst."), Art = "art-icon-copy", OnChosen = OpenTemplates },
        new EditorChoice { Text = Texts.Get("Zufällige Karte"), Detail = Texts.Get("Das Spiel denkt sich eine Karte aus. Du wählst nur die Sterne."), Art = "art-effect-repeat", OnChosen = OpenRandom }
    });

    public static CardData CreateEmpty()
    {
        var card = ScriptableObject.CreateInstance<CardData>();
        card.cardName = Texts.Get("Neue Karte");
        card.lootStars = 1;
        card.effects.Add((CardEffect)BossBlocks.Find(typeof(AttackCardEffect)).Create());
        return card;
    }

    private void OpenTemplates()
    {
        List<CardData> own = _setup.Store.Cards.Select(card => card.Data).ToList();
        foreach (CustomCard card in _setup.Store.Cards)
            _setup.Pictures.Apply(card);
        GameCards.Pick(_sheet, _setup.Cards, own, chosen =>
            _onEdit(_setup.Store.Find(chosen) is CustomCard card ? _setup.Store.Copy(card) : _setup.Store.Add(CopyGameCard(chosen), new BossPicture { template = chosen.name })));
    }

    // Cards of a hero become loot, because own cards are won.
    public static CardData CopyGameCard(CardData original)
    {
        CardData card = CardStore.Copy(original);
        if (card.isItem)
            return card;
        card.heroType = HeroType.All;
        card.classType = ClassType.All;
        card.lootStars = Mathf.Max(1, card.lootStars);
        return card;
    }

    private void OpenRandom()
    {
        int stars = 3;
        _sheet.Open(Texts.Get("Zufällige Karte"), content =>
        {
            EditorParts.Number(content, Texts.Get("Sterne"), stars, 1, HeroGroup.MaxRank, true, chosen => stars = (int)chosen);
            EditorParts.Text(content, "ed-hint", Texts.Get("Je mehr Sterne, desto stärker die Karte."));
            EditorParts.Button(content, Texts.Get("Karte erfinden"), "ed-wide-button", () =>
            {
                (CardData card, string template) = CardGenerator.Create(new SystemRandom(), stars, _setup.Cards);
                _sheet.Close();
                _onEdit(_setup.Store.Add(card, new BossPicture { template = template }));
            }, "invent-card-button");
        });
    }
}
