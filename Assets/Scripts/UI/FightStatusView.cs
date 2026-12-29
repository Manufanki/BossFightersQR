using UnityEngine.UIElements;

// Round counter, the button to report a defeat, the final result and the way back to the menu.
public sealed class FightStatusView : HudView
{
    private const string DefeatText = "Heroes defeated";
    private const string ConfirmText = "Really end the fight?";

    private readonly Label _roundLabel;
    private readonly Button _defeatButton;
    private readonly Button _menuButton;
    private bool _isConfirming;

    public FightStatusView(VisualElement root, GameSession session) : base(session)
    {
        _roundLabel = root.Q<Label>("round-label");
        _defeatButton = root.Q<Button>("report-defeat-button");
        _menuButton = root.Q<Button>("back-to-menu-button");

        BindClick(_defeatButton, HandleDefeatClicked);
        BindClick(_menuButton, GameScenes.OpenMenu);
        Bind(() => session.OnRoundChanged += HandleRoundChanged, () => session.OnRoundChanged -= HandleRoundChanged);
        Bind(() => session.OnPhaseChanged += HandlePhaseChanged, () => session.OnPhaseChanged -= HandlePhaseChanged);
        Bind(() => session.OnGameEnded += HandleGameEnded, () => session.OnGameEnded -= HandleGameEnded);
        Refresh();
    }

    // The first click only asks for confirmation; the next phase withdraws the question.
    private void HandleDefeatClicked()
    {
        if (_isConfirming)
        {
            Session.ReportDefeat();
            return;
        }

        _isConfirming = true;
        Refresh();
    }

    private void HandleRoundChanged(int round) => Refresh();
    private void HandleGameEnded(GameOutcome outcome) => Refresh();

    private void HandlePhaseChanged(GamePhase phase)
    {
        _isConfirming = false;
        Refresh();
    }

    private void Refresh()
    {
        _roundLabel.text = Session.IsGameOver ? $"{Session.Outcome} in round {Session.Round}" : $"Round {Session.Round}";
        _defeatButton.text = _isConfirming ? ConfirmText : DefeatText;
        _defeatButton.EnableInClassList("report-defeat-button--confirm", _isConfirming);
        SetVisible(_defeatButton, !Session.IsGameOver);
        SetVisible(_menuButton, Session.IsGameOver);
    }
}
