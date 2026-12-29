using System;

// Base for all card effects; concrete effects are added via [SerializeReference] on CardData.
// To add an effect, create a [Serializable] subclass and implement Resolve; nothing else has
// to change.
[Serializable]
public abstract class CardEffect
{
    public abstract void Resolve(IEffectContext context);
}
