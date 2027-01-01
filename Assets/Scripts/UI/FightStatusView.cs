using UnityEngine.UIElements;

// Round counter and the skull button to give up the fight.
public sealed class FightStatusView : HudView
{
    private readonly Label _roundLabel;
    private readonly Button _defeatButton;
    private readonly Label _question;
    private bool _isConfirming;

    public FightStatusView(VisualElement root, GameSession session, IFightControl control) : base(session, control)
    {
        _roundLabel = root.Q<Label>("round-label");
        _defeatButton = root.Q<Button>("report-defeat-button");
        _question = root.Q<Label>("defeat-question");

        BindClick(_defeatButton, HandleDefeatClicked);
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
            Control.Submit(FightMove.Of(FightAction.GiveUp));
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
        _roundLabel.text = Session.Round.ToString();
        SetVisible(_question, _isConfirming && !Session.IsGameOver);
        SetVisible(_defeatButton, !Session.IsGameOver);
    }
}
