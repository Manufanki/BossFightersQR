using System;
using System.Collections.Generic;
using UnityEngine;

// A hero seat at the table: identity, the per-round action budget, and the cards played
// this round. The state of a card being resolved lives in CardResolution. HP, hands, and
// piles stay physical per the rulebook.
[Serializable]
public class Player
{
    [SerializeField] private int playerNumber;
    [SerializeField] private HeroType heroType;
    [SerializeField] private ClassType classType;

    private List<CardData> _playedCards = new List<CardData>();

    public int PlayerNumber => playerNumber;
    public HeroType HeroType => heroType;
    public ClassType ClassType => classType;

    public int ActionsRemaining { get; private set; }
    public bool HasActionsRemaining => ActionsRemaining > 0;

    public IReadOnlyList<CardData> PlayedCards => PlayedCardsList;

    // Bonus damage added to this player's next attack effect, then consumed.
    public int PendingAttackBoost { get; private set; }

    // Unity-deserialized instances skip the constructor, so initialize this on first use.
    private List<CardData> PlayedCardsList => _playedCards ??= new List<CardData>();

    public event Action<Player> OnActionsChanged;

    public Player(int playerNumber)
    {
        this.playerNumber = playerNumber;
    }

    // Resets the action budget and clears all per-round turn state (called each Action phase).
    public void StartRound(int actionsPerRound)
    {
        ActionsRemaining = actionsPerRound;
        PlayedCardsList.Clear();
        PendingAttackBoost = 0;
        OnActionsChanged?.Invoke(this);
    }

    public void UseAction()
    {
        if (ActionsRemaining > 0)
        {
            ActionsRemaining--;
            OnActionsChanged?.Invoke(this);
        }
    }

    public void AddActions(int amount)
    {
        if (amount > 0)
        {
            ActionsRemaining += amount;
            OnActionsChanged?.Invoke(this);
        }
    }

    public void RecordPlayedCard(CardData card)
    {
        PlayedCardsList.Add(card);
    }

    public void AddPendingAttackBoost(int amount)
    {
        if (amount > 0)
            PendingAttackBoost += amount;
    }

    // Returns the pending boost once and clears it.
    public int ConsumePendingAttackBoost()
    {
        int boost = PendingAttackBoost;
        PendingAttackBoost = 0;
        return boost;
    }
}
