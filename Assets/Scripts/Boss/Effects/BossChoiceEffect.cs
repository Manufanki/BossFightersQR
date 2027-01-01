using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// One answer and what it does. Its effects reach the answering hero as Active Player.
[Serializable]
public class BossChoiceOption
{
    public string text;
    [SerializeReference] public List<BossEffect> effects = new List<BossEffect>();
}

// Every targeted hero decides between the options.
[Serializable]
public class BossChoiceEffect : BossHeroEffect
{
    [TextArea] public string question;
    [Tooltip("How often the hero has to decide. With two options, the hero answers once how often they take the first one.")]
    public BossEffectValue times = new BossEffectValue { constant = 1 };
    public List<BossChoiceOption> options = new List<BossChoiceOption>();

    public override IEnumerable<BossEffect> Children => options.SelectMany(option => option.effects);

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int count = context.Evaluate(times);
        string often = count > 1 ? Texts.Format($" {count}-mal") : string.Empty;
        return Prepare(context, who => Texts.Format($"Entscheidung{often} für {who}: {string.Join(Texts.Get(" oder "), options.Select(option => option.text))}."),
            times.IsVariable, player =>
            {
                if (count > 0 && options.Count > 0)
                    Ask(context.ForHero(player), player, count);
            });
    }

    private void Ask(IBossEffectContext context, Player player, int count)
    {
        if (count > 1 && options.Count == 2)
        {
            bool costsHandCards = options[0].effects.Exists(effect => effect is BossCardsEffect cards && cards.action is BossCardAction.DiscardFromHand or BossCardAction.LoseFromHand);
            context.Ask(Texts.Format($"{player.DisplayName}: Du entscheidest {count}-mal zwischen „{options[0].text}“ und „{options[1].text}“. Wie oft wählst du „{options[0].text}“?"),
                Enumerable.Range(0, count + 1).Select(first => new ChoiceOption(first.ToString(), () =>
                {
                    Apply(context, options[0], first);
                    Apply(context, options[1], count - first);
                })).ToArray(), new Question(costsHandCards ? QuestionKind.HandCardsOrElse : QuestionKind.Other, count, player));
            return;
        }

        for (int i = 0; i < count; i++)
            context.Ask($"{player.DisplayName}: {question}",
                options.Select(option => new ChoiceOption(option.text, () => Apply(context, option, 1))).ToArray(),
                new Question(QuestionKind.BossChoice, hero: player) { Outcomes = options.Select(option => option.effects).ToArray() });
    }

    private static void Apply(IBossEffectContext context, BossChoiceOption option, int times)
    {
        for (int i = 0; i < times; i++)
            foreach (BossEffect effect in option.effects.Where(effect => effect != null))
                effect.Prepare(context).Apply();
    }

    public override void Check(BossNames names)
    {
        times.Check(names);
        if (options.Count < 2)
            names.Report(names.Owner, Texts.Get("Eine Entscheidung braucht mindestens zwei Antworten."));
    }
}
