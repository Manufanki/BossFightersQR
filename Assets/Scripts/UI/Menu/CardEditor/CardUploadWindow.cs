using System;
using System.Collections.Generic;
using System.Linq;

// Everything between „Hochladen“ and a card that everybody finds in the library.
public sealed class CardUploadWindow
{
    // Tells cards apart from bosses after signing in.
    public const string NotePrefix = "card-";

    private const int LongestCardName = 60;

    private readonly ICommunityService _service;
    private readonly EditorSheet _sheet;
    private readonly UploadDialog _dialog;
    private readonly CardUploader _uploader;
    private readonly Action _onChanged;

    public CardUploadWindow(ICommunityService service, CardStore store, EditorSheet sheet, Action onChanged)
    {
        _service = service;
        _sheet = sheet;
        _onChanged = onChanged;
        _dialog = new UploadDialog(service, sheet);
        _uploader = new CardUploader(service, store);
    }

    public void Open(CustomCard card)
    {
        List<string> problems = CardCheck.Run(card.Data);
        string name = card.Data.cardName;
        if (problems.Count > 0)
            _sheet.Message(Texts.Get("Noch nicht bereit"), string.Join("\n", problems));
        else if (name.Trim().Length > LongestCardName || name.IndexOfAny(new[] { '<', '>' }) >= 0)
            _sheet.Message(Texts.Get("Noch nicht bereit"), Texts.Format($"Der Name darf höchstens {LongestCardName} Zeichen haben und kein < oder > enthalten."));
        else if (!_service.IsSignedIn)
            _dialog.AskToSignIn(NotePrefix + card.Id);
        else
        {
            var renewed = new List<CustomCard>();
            _dialog.AskForName(Texts.Get("Karte hochladen"), Texts.Format($"Danach findet jeder „{name}“ in der Kartenbibliothek, kann sie drucken und damit spielen."),
                (author, onProgress, onDone) => _uploader.Upload(card, author, renewed, onProgress, error => onDone(error.Length > 0 ? CardErrors.Describe(error) : string.Empty)),
                () => Texts.Format($"„{name}“ steht jetzt in der Kartenbibliothek. Ihr QR-Code gehört nur ihr.") + DescribeNewCodes(renewed), _onChanged);
        }
    }

    // Empty if every card kept its code.
    public static string DescribeNewCodes(IEnumerable<CustomCard> cards)
    {
        string[] names = cards.Distinct().Select(card => $"„{card.Data.cardName}“").ToArray();
        return names.Length == 0 ? string.Empty : Texts.Format($"\n\nEin QR-Code war schon vergeben, darum gibt es einen neuen für: {string.Join(", ", names)}. Falls ihr sie schon ausgedruckt habt, druckt sie bitte noch einmal.");
    }

    public void AskToSignIn() => _dialog.AskToSignIn(NotePrefix);

    public void AskToRemove(string id, string name) => _sheet.Ask(Texts.Get("Offline nehmen?"), Texts.Format($"Danach findet niemand mehr „{name}“ in der Kartenbibliothek. Wer sie schon aktiviert hat, behält sie."), Texts.Get("Offline nehmen"),
        () => _uploader.Remove(id, error =>
        {
            _onChanged();
            if (error.Length > 0)
                _sheet.Message(Texts.Get("Das ging nicht"), CardErrors.Describe(error));
        }));
}
