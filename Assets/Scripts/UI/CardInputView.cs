using UnityEngine;
using UnityEngine.UIElements;

// Manual card entry for testing without a camera.
public sealed class CardInputView : HudView
{
    private readonly TextField _cardId;

    public CardInputView(VisualElement root, GameSession session, IFightControl control) : base(session, control)
    {
        _cardId = root.Q<TextField>("card-id-input");
        Button playButton = root.Q<Button>("play-card-button");

        Bind(() => playButton.clicked += PlayCard, () => playButton.clicked -= PlayCard);
        Bind(() => _cardId.RegisterCallback<KeyDownEvent>(HandleKeyDown), () => _cardId.UnregisterCallback<KeyDownEvent>(HandleKeyDown));
    }

    private void PlayCard()
    {
        if (Control.Submit(FightMove.Play(FightAction.ScanCard, _cardId.value)))
            _cardId.value = string.Empty;
    }

    private void HandleKeyDown(KeyDownEvent eventData)
    {
        if (eventData.keyCode != KeyCode.Return && eventData.keyCode != KeyCode.KeypadEnter)
            return;

        PlayCard();
        eventData.StopPropagation();
    }
}
