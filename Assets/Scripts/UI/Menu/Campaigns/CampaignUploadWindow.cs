using System;
using System.Collections.Generic;
using System.Linq;

// Everything between „Hochladen“ and a campaign that everybody can play.
public sealed class CampaignUploadWindow
{
    // Tells campaigns apart from bosses after signing in.
    public const string NotePrefix = "campaign-";

    private readonly CampaignEditorSetup _setup;
    private readonly EditorSheet _sheet;
    private readonly UploadDialog _dialog;
    private readonly CampaignUploader _uploader;
    private readonly Action _onChanged;

    public CampaignUploadWindow(CampaignEditorSetup setup, EditorSheet sheet, Action onChanged)
    {
        _setup = setup;
        _sheet = sheet;
        _onChanged = onChanged;
        _dialog = new UploadDialog(setup.Service, sheet);
        _uploader = new CampaignUploader(setup.Service, setup.Store, setup.Bosses, setup.Cards);
    }

    public void Open(CustomCampaign campaign)
    {
        CampaignContent content = _setup.Open(campaign);
        List<CampaignProblem> problems = CampaignCheck.Run(content).Where(problem => !problem.IsHint).ToList();
        string title = campaign.Plan.title;
        if (problems.Count > 0)
            _sheet.Message(Texts.Get("Noch nicht bereit"), string.Join("\n", problems.Select(problem => problem.Stage >= 0 ? Texts.Format($"Etappe {problem.Stage + 1}: {problem.Text}") : problem.Text)));
        else if (title.IndexOfAny(new[] { '<', '>' }) >= 0)
            _sheet.Message(Texts.Get("Noch nicht bereit"), Texts.Get("Der Name darf kein < oder > enthalten."));
        else if (!_setup.Service.IsSignedIn)
            _dialog.AskToSignIn(NotePrefix + campaign.Id);
        else
        {
            var renewed = new List<CustomCard>();
            _dialog.AskForName(Texts.Get("Kampagne hochladen"), Texts.Format($"Danach kann jeder „{title}“ sehen, spielen und als Vorlage nehmen. Monster, eigene Karten und Bilder reisen mit."),
                (author, onProgress, onDone) => _uploader.Upload(campaign, content, author, renewed, onProgress, error => onDone(error.Length > 0 ? CampaignErrors.Describe(error) : string.Empty)),
                () => Texts.Format($"„{title}“ steht jetzt unter „Alle Kampagnen“.") + CardUploadWindow.DescribeNewCodes(renewed), _onChanged);
        }
    }

    public void AskToSignIn() => _dialog.AskToSignIn(NotePrefix);

    public void AskToRemove(CampaignEntry entry) => _sheet.Ask(Texts.Get("Offline nehmen?"), Texts.Format($"Danach kann niemand mehr „{entry.name}“ spielen. Auf diesem Gerät gespeicherte Kampagnen bleiben."), Texts.Get("Offline nehmen"),
        () => _uploader.Remove(entry, error =>
        {
            _onChanged();
            if (error.Length > 0)
                _sheet.Message(Texts.Get("Das ging nicht"), CampaignErrors.Describe(error));
        }));
}
