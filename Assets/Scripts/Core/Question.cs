using System.Collections.Generic;

// What the players are asked. The texts are for people and depend on the language, so everything
// that answers by itself, such as the simulated heroes, looks at this instead.
public enum QuestionKind
{
    Other,

    // Choose a hero.
    Protect,
    Heal,
    HealAnother,
    RemoveTokens,
    ExtraTurn,
    PlayFromPile,
    CleanseAttack,
    RedirectAttack,
    RemoveCurse,

    // Choose an answer.
    Fire,
    HandCards,
    DwarfAttack,
    PreventAbility,
    PreventLoss,
    TokenToRemove,
    TokenToTake,
    CurseToRemove,
    HandCardsOrElse,
    BossChoice
}

public sealed class Question
{
    public static readonly Question None = new Question(QuestionKind.Other);

    public QuestionKind Kind { get; }
    public int Amount { get; }

    // The hero the question is about, or null.
    public Player Hero { get; }

    // The tokens the answers stand for, in the same order.
    public IReadOnlyList<StatusEffectType> Tokens { get; set; }

    // What the answers to a BossChoice do, in the same order.
    public IReadOnlyList<IReadOnlyList<BossEffect>> Outcomes { get; set; }

    // The card that asks, or null.
    public CardData Card { get; set; }

    public Question(QuestionKind kind, int amount = 0, Player hero = null)
    {
        Kind = kind;
        Amount = amount;
        Hero = hero;
    }
}
