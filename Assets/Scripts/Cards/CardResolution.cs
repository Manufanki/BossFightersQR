using System.Collections.Generic;

// State of one card while it resolves: its remaining effects and the last chosen target.
// Kept per card (not per player) so a card can be suspended while an extra turn plays
// another card, even when the same player takes that turn.
public class CardResolution
{
    private readonly Queue<CardEffect> _remainingEffects = new Queue<CardEffect>();

    public Player Player { get; }
    public CardData Card { get; }
    public int EffectCount { get; }
    public int RemainingEffectCount => _remainingEffects.Count;
    public Player LastSelectedTarget { get; private set; }
    public bool IsWaitingForInteraction { get; private set; }
    public bool IsFinished { get; private set; }

    public CardResolution(Player player, CardData card)
    {
        Player = player;
        Card = card;

        if (card.effects != null)
        {
            foreach (CardEffect effect in card.effects)
                _remainingEffects.Enqueue(effect);
        }
        EffectCount = _remainingEffects.Count;
    }

    public CardEffect DequeueEffect() => _remainingEffects.Dequeue();
    public void SelectTarget(Player target) => LastSelectedTarget = target;
    public void PauseForInteraction() => IsWaitingForInteraction = true;
    public void ResumeFromInteraction() => IsWaitingForInteraction = false;
    public void Finish() => IsFinished = true;
}
