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
    private readonly CardUploadWindow _upload;
    private readonly Label _account;
    private readonly Button _accountButton;
    // What this person has uploaded, as soon as the server has answered.
    private List<CardEntry> _online = new List<CardEntry>();
    private bool _isShown;

    public MyCardsScreen(VisualElement root, CardEditorSetup setup, EditorSheet sheet, Action onBack, Action<CustomCard> onEdit) : base(root, "my-cards-screen")
    {
        _setup = setup;
        _sheet = sheet;
        _onEdit = onEdit;
        _hint = root.Q<Label>("my-cards-hint");
        _list = root.Q("my-cards-list");
        _account = root.Q<Label>("cards-account-text");
        _accountButton = root.Q<Button>("cards-account-button");
        _upload = new CardUploadWindow(setup.Service, setup.Store, sheet, () =>
        {
            if (_isShown)
                Refresh();
        });
        BindClick(_accountButton, ChangeAccount);
        BindClick(root.Q<Button>("my-cards-back-button"), onBack);
        BindClick(root.Q<Button>("new-card-button"), OpenNew);
    }

    public override void SetActive(bool isActive)
    {
        base.SetActive(isActive);
        _isShown = isActive;
    }

    public void Refresh()
    {
        ShowList();
        if (!_setup.Service.IsSignedIn)
            return;
        _setup.Service.ListCards(string.Empty, true, 0, reply =>
        {
            // Without an answer the list shows what this device remembers.
            if (!_isShown || reply.error.Length > 0 || !_setup.Service.IsSignedIn)
                return;
            UploadDialog.RememberName(reply.author);
            _online = reply.cards;
            ShowList();
        });
    }

    // After signing in the players go on with the card they wanted to upload.
    public void ContinueUpload(string id)
    {
        if (_setup.Store.FindById(id) is CustomCard card)
            _upload.Open(card);
    }

    private void ChangeAccount()
    {
        if (!_setup.Service.IsSignedIn)
        {
            _upload.AskToSignIn();
            return;
        }
        _setup.Service.SignOut();
        _online.Clear();
        ShowList();
    }

    private void ShowList()
    {
        List<CustomCard> cards = _setup.Store.Cards.ToList();
        _hint.text = cards.Count == 0 && _online.Count == 0 ? Texts.Get("Hier entstehen eure eigenen Beutekarten und Gegenstände.") : Texts.Get("Tippt auf eine Karte, um sie zu bearbeiten.");
        _hint.text += Texts.Get(" Spielen könnt ihr sie im Probekampf und als Beute eurer Kampagnen, Gegenstände auch im Schnellen Spiel. Hochgeladene Karten stehen in der Kartenbibliothek und gelten dort aktiviert in jedem Kampf.");
        if (_setup.Store.Unreadable > 0)
            _hint.text += Texts.Format($" {_setup.Store.Unreadable} gespeicherte Karten kann diese Version nicht lesen.");
        _account.text = _setup.Service.IsSignedIn ? Texts.Get("Angemeldet") : Texts.Get("Zum Hochladen anmelden");
        _accountButton.text = _setup.Service.IsSignedIn ? Texts.Get("Abmelden") : Texts.Get("Anmelden");
        _list.Clear();
        foreach (CustomCard card in cards)
            _list.Add(CreateEntry(card));
        foreach (CardEntry entry in _online.Where(entry => _setup.Store.FindById(entry.LocalId) == null))
            if (CreateOnlineEntry(entry) is VisualElement tile)
                _list.Add(tile);
    }

    // A card from another device of this person. It shows its picture once it is here.
    private VisualElement CreateOnlineEntry(CardEntry entry)
    {
        CustomCard card = CardUploader.Read(entry);
        if (card == null)
            return null;
        if (card.Picture.file.Length == 0)
            _setup.Pictures.Apply(card);
        VisualElement box = EditorParts.Box("my-card");
        box.Add(new CardView(card.Data, () => Fetch(card)) { name = "online-card" });
        EditorParts.Text(box, "my-card-state", Texts.Get("Nur online. Antippen holt sie auf dieses Gerät."));
        EditorParts.Button(box, Texts.Get("Offline nehmen"), "ed-button", () => _upload.AskToRemove(entry.id, entry.name), "my-card-remove").AddToClassList("my-card-upload");
        return box;
    }

    private void Fetch(CustomCard card)
    {
        if (card.Picture.file.Length == 0)
        {
            Keep(null);
            return;
        }
        _hint.text = Texts.Format($"„{card.Data.cardName}“ wird geladen …");
        _setup.Service.DownloadPicture(card.Picture.file, bytes =>
        {
            if (!_isShown)
                return;
            if (bytes != null)
            {
                Keep(bytes);
                return;
            }
            ShowList();
            _sheet.Message(Texts.Get("Das ging nicht"), CardErrors.Describe(CommunityErrors.NoConnection));
        });

        void Keep(byte[] picture)
        {
            card.Author = string.Empty;
            if (_setup.Store.FindById(card.Id) == null)
                _setup.Store.Add(card, _ => picture, card.Id);
            ShowList();
        }
    }

    private VisualElement CreateEntry(CustomCard card)
    {
        _setup.Pictures.Apply(card);
        VisualElement entry = EditorParts.Box("my-card");
        entry.Add(new CardView(card.Data, () => _onEdit(card)) { name = "my-card" });
        CardEntry online = _online.Find(other => other.LocalId == card.Id);
        bool isOnline = card.Online.changed.Length > 0 || online != null;
        bool isNew = card.Online.changed != card.Changed;
        EditorParts.Text(entry, "my-card-state", !isOnline ? Texts.Get("Nur auf diesem Gerät") : isNew ? Texts.Get("Online, aber noch ohne die letzten Änderungen") : Texts.Get("Online"));
        if (!isOnline || isNew)
            EditorParts.Button(entry, isOnline ? Texts.Get("Aktualisieren") : Texts.Get("Hochladen"), "ed-button", () => _upload.Open(card), "my-card-upload").AddToClassList("my-card-upload");
        else if (online != null)
            EditorParts.Button(entry, Texts.Get("Offline nehmen"), "ed-button", () => _upload.AskToRemove(online.id, online.name), "my-card-remove").AddToClassList("my-card-upload");
        VisualElement buttons = EditorParts.Box("my-card-buttons", entry);
        EditorParts.Icon(buttons, "art-icon-copy", () =>
        {
            _setup.Store.Copy(card);
            Refresh();
        }, "my-card-copy");
        EditorParts.Icon(buttons, "art-trash", () => _sheet.Ask(Texts.Get("Karte löschen?"), (isOnline ? Texts.Format($"„{card.Data.cardName}“ verschwindet von diesem Gerät, bleibt aber online.") : Texts.Format($"„{card.Data.cardName}“ ist danach für immer weg.")) + MyBossesScreen.DescribeUse(_setup.FindCampaigns(card.Data.name)), Texts.Get("Löschen"), () =>
        {
            _setup.Store.Delete(card);
            Refresh();
        }), "my-card-delete");
        return entry;
    }

    private void OpenNew() => _sheet.Pick(Texts.Get("Neue Karte"), new List<EditorChoice>
    {
        new EditorChoice { Text = Texts.Get("Leer anfangen"), Detail = Texts.Get("Ein einfacher Angriff. Alles andere baust du selbst."), Art = "art-effect-special", OnChosen = () => _onEdit(_setup.Store.Add(CreateEmpty())) },
        new EditorChoice { Text = Texts.Get("Neuer Gegenstand"), Detail = Texts.Get("Liegt im Kampf wie der Rucksack im Reiter „Gegenstände“ und lässt sich immer wieder benutzen."), Art = "art-gem", OnChosen = () => _onEdit(_setup.Store.Add(CreateEmptyItem())) },
        new EditorChoice { Text = Texts.Get("Karte als Vorlage"), Detail = Texts.Get("Eine Kopie einer bisherigen Karte, die du umbauen kannst."), Art = "art-icon-copy", OnChosen = OpenTemplates },
        new EditorChoice { Text = Texts.Get("Zufällige Karte"), Detail = Texts.Get("Das Spiel denkt sich eine Karte aus. Du wählst nur die Sterne."), Art = "art-effect-repeat", OnChosen = OpenRandom },
        new EditorChoice { Text = Texts.Get("Zufälliger Gegenstand"), Detail = Texts.Get("Das Spiel denkt sich einen Gegenstand aus."), Art = "art-effect-repeat", OnChosen = InventItem }
    });

    public static CardData CreateEmpty()
    {
        var card = ScriptableObject.CreateInstance<CardData>();
        card.cardName = Texts.Get("Neue Karte");
        card.lootStars = 1;
        card.effects.Add((CardEffect)BossBlocks.Find(typeof(AttackCardEffect)).Create());
        return card;
    }

    public static CardData CreateEmptyItem()
    {
        var item = ScriptableObject.CreateInstance<CardData>();
        item.cardName = Texts.Get("Neuer Gegenstand");
        item.isItem = true;
        item.effects.Add((CardEffect)BossBlocks.Find(typeof(HealCardEffect)).Create());
        return item;
    }

    private void InventItem()
    {
        (CardData item, string template) = CardGenerator.CreateItem(new SystemRandom(), _setup.Cards);
        _onEdit(_setup.Store.Add(item, new BossPicture { template = template }));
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
