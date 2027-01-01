using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// Everything between „Hochladen“ and a boss that everybody can play: signing in, the name of the
// author, and waiting.
public sealed class UploadWindow
{
    private const int ShortestName = 2;
    private const int LongestName = 24;
    private const int LongestBossName = 60;
    private const string NameKey = "AuthorName";

    private readonly ICommunityService _service;
    private readonly EditorSheet _sheet;
    private readonly BossUploader _uploader;
    private readonly Action _onChanged;

    public UploadWindow(ICommunityService service, EditorSetup setup, EditorSheet sheet, Action onChanged)
    {
        _service = service;
        _sheet = sheet;
        _onChanged = onChanged;
        _uploader = new BossUploader(service, setup.Store, setup.Pictures);
    }

    // The name from the server, for devices where nobody has uploaded before.
    public static void RememberName(string name)
    {
        if (name.Length > 0)
            PlayerPrefs.SetString(NameKey, name);
    }

    public void Open(CustomBoss boss)
    {
        List<BossProblem> problems = BossCheck.Run(boss.Data);
        if (problems.Count > 0)
            _sheet.Message(Texts.Get("Noch nicht bereit"), string.Join("\n", problems.Select(problem => problem.Text)));
        else if (boss.Data.bossName.Trim().Length > LongestBossName || boss.Data.bossName.IndexOfAny(new[] { '<', '>' }) >= 0)
            _sheet.Message(Texts.Get("Noch nicht bereit"), Texts.Format($"Der Name darf höchstens {LongestBossName} Zeichen haben und kein < oder > enthalten."));
        else if (!_service.IsSignedIn)
            AskToSignIn(boss);
        else
            AskForName(boss);
    }

    public void AskToSignIn(CustomBoss boss = null)
    {
        if (!_service.CanSignIn)
        {
            _sheet.Message(Texts.Get("Anmelden"), Texts.Get("Anmelden geht nur in der Web-Version des Spiels."));
            return;
        }
        _sheet.Open(Texts.Get("Anmelden"), content =>
        {
            EditorParts.Text(content, "ed-sheet-text", Texts.Get("Zum Hochladen braucht ihr ein Google-Konto. Zum Spielen nicht.\n\nEuer Name und eure Adresse bei Google werden niemandem gezeigt. Ihr denkt euch gleich einen eigenen Namen aus."));
            EditorParts.Button(content, Texts.Get("Mit Google anmelden"), "ed-wide-button", () => _service.SignIn(boss?.Id ?? string.Empty), "sign-in-button");
        }, isQuestion: true);
    }

    private void AskForName(CustomBoss boss) => _sheet.Open(Texts.Get("Boss hochladen"), content =>
    {
        string name = PlayerPrefs.GetString(NameKey, string.Empty);
        Button start = null;
        EditorParts.Text(content, "ed-sheet-text", Texts.Format($"Danach kann jeder „{boss.Data.bossName}“ sehen, spielen und als Vorlage nehmen."));
        EditorParts.Input(EditorParts.Row(content, Texts.Get("Euer Name als Erfinder")), name, false, typed =>
        {
            name = typed;
            start.SetEnabled(IsGoodName(name));
        }, LongestName).name = "author-input";
        EditorParts.Text(content, "ed-hint", Texts.Get("Ladet nur Bilder und Texte hoch, die ihr selbst gemacht habt oder benutzen dürft."));
        Label progress = EditorParts.Text(content, "ed-hint", string.Empty);
        start = EditorParts.Button(content, Texts.Get("Hochladen"), "ed-wide-button", () =>
        {
            start.SetEnabled(false);
            PlayerPrefs.SetString(NameKey, name.Trim());
            Upload(boss, name.Trim(), progress, () => start.SetEnabled(true));
        }, "upload-start");
        start.SetEnabled(IsGoodName(name));
    }, isQuestion: true);

    private static bool IsGoodName(string name) => name.Trim().Length >= ShortestName && name.IndexOfAny(new[] { '<', '>' }) < 0;

    // Closing the window does not stop it.
    private void Upload(CustomBoss boss, string author, Label progress, Action onFailed) => _uploader.Upload(boss, author,
        done => progress.text = Texts.Format($"Wird hochgeladen: {done * 100:F0} %"), error =>
    {
        bool isOpen = progress.panel != null;
        if (error.Length > 0 && isOpen)
        {
            progress.text = CommunityErrors.Describe(error);
            onFailed();
            return;
        }
        if (isOpen)
            _sheet.Close();
        _onChanged();
        if (error.Length > 0)
            _sheet.Message(Texts.Get("Nicht hochgeladen"), CommunityErrors.Describe(error));
        else if (isOpen)
            _sheet.Message(Texts.Get("Hochgeladen"), Texts.Format($"„{boss.Data.bossName}“ steht jetzt unter „Alle Bosse“."));
    });

    public void AskToRemove(CommunityEntry entry) => _sheet.Ask(Texts.Get("Offline nehmen?"), Texts.Format($"Danach kann niemand mehr „{entry.name}“ spielen. Auf diesem Gerät gespeicherte Bosse bleiben."), Texts.Get("Offline nehmen"),
        () => _uploader.Remove(entry, error =>
        {
            _onChanged();
            if (error.Length > 0)
                _sheet.Message(Texts.Get("Das ging nicht"), CommunityErrors.Describe(error));
        }));
}
