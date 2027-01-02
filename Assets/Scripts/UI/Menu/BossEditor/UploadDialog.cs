using System;
using UnityEngine;
using UnityEngine.UIElements;

// What every upload asks for: an account and the name of the author.
public sealed class UploadDialog
{
    private const int ShortestName = 2;
    private const int LongestName = 24;
    private const string NameKey = "AuthorName";

    private readonly ICommunityService _service;
    private readonly EditorSheet _sheet;

    public UploadDialog(ICommunityService service, EditorSheet sheet)
    {
        _service = service;
        _sheet = sheet;
    }

    // The name from the server, for devices where nobody has uploaded before.
    public static void RememberName(string name)
    {
        if (name.Length > 0)
            PlayerPrefs.SetString(NameKey, name);
    }

    // The note comes back after signing in.
    public void AskToSignIn(string note = "")
    {
        if (!_service.CanSignIn)
        {
            _sheet.Message(Texts.Get("Anmelden"), Texts.Get("Anmelden geht nur in der Web-Version des Spiels."));
            return;
        }
        _sheet.Open(Texts.Get("Anmelden"), content =>
        {
            EditorParts.Text(content, "ed-sheet-text", Texts.Get("Zum Hochladen braucht ihr ein Google-Konto. Zum Spielen nicht.\n\nEuer Name und eure Adresse bei Google werden niemandem gezeigt. Ihr denkt euch gleich einen eigenen Namen aus."));
            EditorParts.Button(content, Texts.Get("Mit Google anmelden"), "ed-wide-button", () => _service.SignIn(note), "sign-in-button");
        }, isQuestion: true);
    }

    // The upload gets the name and how to show its progress from 0 to 1. Closing the window does not
    // stop it. Its answer is empty or the description of an error.
    public void AskForName(string title, string text, Action<string, Action<float>, Action<string>> upload, Func<string> describeSuccess, Action onChanged) => _sheet.Open(title, content =>
    {
        string name = PlayerPrefs.GetString(NameKey, string.Empty);
        Button start = null;
        EditorParts.Text(content, "ed-sheet-text", text);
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
            upload(name.Trim(), done => progress.text = Texts.Format($"Wird hochgeladen: {done * 100:F0} %"), error =>
            {
                bool isOpen = progress.panel != null;
                if (error.Length > 0 && isOpen)
                {
                    progress.text = error;
                    start.SetEnabled(true);
                    return;
                }
                if (isOpen)
                    _sheet.Close();
                onChanged();
                if (error.Length > 0)
                    _sheet.Message(Texts.Get("Nicht hochgeladen"), error);
                else if (isOpen)
                    _sheet.Message(Texts.Get("Hochgeladen"), describeSuccess());
            });
        }, "upload-start");
        start.SetEnabled(IsGoodName(name));
    }, isQuestion: true);

    private static bool IsGoodName(string name) => name.Trim().Length >= ShortestName && name.IndexOfAny(new[] { '<', '>' }) < 0;
}
