using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// Builds cards in the real menu scene and plays them in a trial.
public partial class BossEditorSceneTests
{
    private static CustomCard SavedCard => new CardStore().Cards.Single();

    private IEnumerator OpenNewCard(string way)
    {
        if (!IsVisible("my-cards-screen"))
            yield return Click(_root.Q<Button>("card-editor-card"));
        yield return Click("new-card-button");
        yield return Pick(way);
    }

    private IEnumerator WaitUntilCardSaved()
    {
        for (float end = Time.realtimeSinceStartup + 30; _root.Q<Label>("card-editor-saved").text != "Gespeichert" && Time.realtimeSinceStartup < end;)
            yield return null;
    }

    [UnityTest]
    public IEnumerator AnEmptyCardGetsANameStarsAndAnEffect()
    {
        yield return OpenNewCard("Leer anfangen");
        Assert.That(IsVisible("card-editor-screen"), Is.True);
        _root.Q("card-name-input").Q<TextField>().value = "Glutklinge";
        yield return Click("add-wirkung");
        yield return Pick("Schutz");
        yield return Click("chip-protection");
        yield return Click(_root.Q("editor-sheet-content").Query<Button>(className: "ed-step").Last());
        yield return Click("editor-sheet-close");
        yield return WaitUntilCardSaved();

        CardData card = SavedCard.Data;
        Assert.That((card.cardName, card.lootStars, card.effects.Count), Is.EqualTo(("Glutklinge", 1, 2)));
        Assert.That(((ProtectionCardEffect)card.effects[1]).protection.constant, Is.EqualTo(3));
        Assert.That(card.description, Is.EqualTo("Nahkampf-Angriff 2.\nSchutz 3."));
        Assert.That(_root.Q("card-preview").Q<Label>(className: "card-text").text, Does.EndWith(card.description));

        yield return Click("card-editor-undo-button");
        Assert.That(SavedCard.Data.effects.Count < 2 || ((ProtectionCardEffect)SavedCard.Data.effects[1]).protection.constant == 2, Is.True);
        yield return Click("card-editor-back-button");
        Assert.That(_root.Query<Button>("my-card").ToList().Count, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator ACardOfTheGameIsATemplate()
    {
        yield return OpenNewCard("Karte als Vorlage");
        yield return Pick("Beute mit 5 Sternen");
        yield return Pick("Hypernova");
        CardData card = SavedCard.Data;
        Assert.That((card.cardName, card.lootStars, card.effects.Count, card.qrId), Is.EqualTo(("Hypernova (Kopie)", 5, 2, SavedCard.Code)));
        Assert.That(_root.Q("card-preview").Q(className: "card-picture").style.backgroundImage.value.texture, Is.Not.Null);
    }

    [UnityTest]
    public IEnumerator ACardBecomesAPdf()
    {
        string path = Path.Combine(FileSaver.Folder, "Magische-Eruption-Kopie.pdf");
        File.Delete(path);
        yield return OpenNewCard("Karte als Vorlage");
        yield return Pick("Beute mit 8 Sternen");
        yield return Pick("Magische Eruption");
        // Twice, because the second time the panel is already there.
        for (int i = 0; i < 2; i++)
        {
            yield return Click("print-card-button");
            for (float end = Time.realtimeSinceStartup + 30; !File.Exists(path) && Time.realtimeSinceStartup < end;)
                yield return null;
            byte[] pdf = File.ReadAllBytes(path);
            Assert.That(pdf.Length, Is.GreaterThan(250000), "The front is empty.");
            Assert.That(System.Text.Encoding.ASCII.GetString(pdf, 0, 8), Is.EqualTo("%PDF-1.4"));
            if (i == 0)
                File.Delete(path);
            Assert.That(_root.Q<Button>("print-card-button").enabledSelf, Is.True);
        }
        File.Copy(path, Path.Combine(FileSaver.Folder, "test-print.pdf"), true);
        File.Delete(path);
    }

    [UnityTest]
    public IEnumerator ARandomCardIsReadyToPlay()
    {
        yield return OpenNewCard("Zufällige Karte");
        yield return Click("invent-card-button");
        Assert.That(IsVisible("card-editor-screen"), Is.True);
        Assert.That(CardCheck.Run(SavedCard.Data), Is.Empty);
    }

    [UnityTest]
    public IEnumerator TheTrialStartsWithTheCardInTheHandAndLeadsBack()
    {
        yield return OpenNewCard("Leer anfangen");
        yield return Click("card-editor-trial-button");
        yield return Pick("Der Steinriese");
        yield return WaitForScene(GameScenes.Fight);
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        CardPiles piles = session.Table.Seats[0];
        Assert.That(piles.Hand.Count(card => card.cardName == "Neue Karte"), Is.EqualTo(1));
        Assert.That(piles.Hand.Count, Is.LessThanOrEqualTo(VirtualTable.GetHandLimit(piles.Player)));
        session.Boss.LoseHP(999);
        yield return SceneManager.LoadSceneAsync(GameScenes.Menu);
        yield return FindRoot();
        Assert.That(IsVisible("card-editor-screen"), Is.True);
        Assert.That(_root.Q<Label>("card-editor-name").text, Is.EqualTo("Neue Karte"));
        Assert.That(new GroupStore().Groups, Is.Empty);
    }

    [UnityTest]
    public IEnumerator AnItemForOnePeopleFindsSomebodyToUseIt([Values("Nur Zwerg", "Nur Elf", "Nur Troll", "Nur Halbling")] string people)
    {
        yield return OpenNewCard("Leer anfangen");
        yield return Click(_root.Query<Button>(className: "ed-option").ToList().Find(button => button.text == "Gegenstand"));
        yield return Click(_root.Q("card-editor-form").Q<Button>(className: "ed-choice"));
        yield return Pick(people);
        yield return Click("card-editor-trial-button");
        yield return Pick("Der Steinriese");
        yield return WaitForScene(GameScenes.Fight);
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        Assert.That(session.Players.Any(player => session.Table.GetItems(player).Any(item => item.cardName == "Neue Karte")), Is.True);
        Assert.That(session.Table.Seats.All(seat => seat.Hand.Count + seat.DrawPile.Count >= HeroDeck.SmallestDeck), Is.True);
    }

    [UnityTest]
    public IEnumerator TheCardEditorFitsPhonesAndTablets([Values("390x844", "360x640", "844x390", "640x360", "768x1024", "1024x768", "1280x720")] string size)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = new RenderTexture(parts[0], parts[1], 24);
        yield return OpenNewCard("Karte als Vorlage");
        yield return Pick("Beute mit 6 Sternen");
        yield return Pick("Kettenblitz");
        yield return Wait(4);
        AssertOnScreen("card-editor-back-button", "card-editor-name", "card-editor-undo-button", "card-editor-redo-button", "card-editor-trial-button");
        VisualElement content = _root.Q("card-editor-form");
        Rect form = content.worldBound;
        Assert.That(form.width, Is.GreaterThan(200));
        foreach (VisualElement row in content.Query(className: "ed-row").ToList().Concat(content.Query(className: "ed-sentence").ToList()).Concat(content.Query(className: "ed-buttons").ToList()))
            foreach (VisualElement child in row.Children())
                Assert.That(child.worldBound.xMax, Is.LessThanOrEqualTo(form.xMax + 1), $"{child.name} in {row.Q<Label>()?.text} is cut off.");
        if (_root.Q("card-editor-preview").resolvedStyle.display == DisplayStyle.None)
            yield return Click("card-editor-eye-button");
        yield return Wait(4);
        Rect card = _root.Q("card-preview").worldBound, screen = _root.worldBound;
        Assert.That(card.width > 0 && card.xMin >= 0 && card.xMax <= screen.xMax, Is.True, $"{card} leaves {screen}");
    }
}
