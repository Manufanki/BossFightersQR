using System;
using System.Collections.Generic;
using System.Linq;

// Everything between „Hochladen“ and a boss that everybody can play.
public sealed class UploadWindow
{
    private const int LongestBossName = 60;

    private readonly ICommunityService _service;
    private readonly EditorSheet _sheet;
    private readonly UploadDialog _dialog;
    private readonly BossUploader _uploader;
    private readonly Action _onChanged;

    public UploadWindow(ICommunityService service, EditorSetup setup, EditorSheet sheet, Action onChanged)
    {
        _service = service;
        _sheet = sheet;
        _onChanged = onChanged;
        _dialog = new UploadDialog(service, sheet);
        _uploader = new BossUploader(service, setup.Store, setup.Pictures);
    }

    public void Open(CustomBoss boss)
    {
        List<BossProblem> problems = BossCheck.Run(boss.Data);
        if (problems.Count > 0)
            _sheet.Message(Texts.Get("Noch nicht bereit"), string.Join("\n", problems.Select(problem => problem.Text)));
        else if (boss.Data.bossName.Trim().Length > LongestBossName || boss.Data.bossName.IndexOfAny(new[] { '<', '>' }) >= 0)
            _sheet.Message(Texts.Get("Noch nicht bereit"), Texts.Format($"Der Name darf höchstens {LongestBossName} Zeichen haben und kein < oder > enthalten."));
        else if (!_service.IsSignedIn)
            _dialog.AskToSignIn(boss.Id);
        else
            _dialog.AskForName(Texts.Get("Boss hochladen"), Texts.Format($"Danach kann jeder „{boss.Data.bossName}“ sehen, spielen und als Vorlage nehmen."),
                (author, onProgress, onDone) => _uploader.Upload(boss, author, onProgress, error => onDone(error.Length > 0 ? CommunityErrors.Describe(error) : string.Empty)),
                () => Texts.Format($"„{boss.Data.bossName}“ steht jetzt unter „Alle Bosse“."), _onChanged);
    }

    public void AskToSignIn() => _dialog.AskToSignIn();

    public void AskToRemove(CommunityEntry entry) => _sheet.Ask(Texts.Get("Offline nehmen?"), Texts.Format($"Danach kann niemand mehr „{entry.name}“ spielen. Auf diesem Gerät gespeicherte Bosse bleiben."), Texts.Get("Offline nehmen"),
        () => _uploader.Remove(entry, error =>
        {
            _onChanged();
            if (error.Length > 0)
                _sheet.Message(Texts.Get("Das ging nicht"), CommunityErrors.Describe(error));
        }));
}
