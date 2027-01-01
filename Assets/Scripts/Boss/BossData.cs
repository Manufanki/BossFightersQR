using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A boss definition: base stats, attacks, forms, parts, the modular trigger list, and what the
// menu shows. See Plan/Bosskonzept.md for how the pieces work together.
[CreateAssetMenu(fileName = "NewBoss", menuName = "BossFightersQR/Boss Data")]
public class BossData : ScriptableObject
{
    public string bossName;
    [Tooltip("Health at the difficulty Advanced. The other difficulties are a percentage of it.")]
    public int maxHP = 50;
    [Tooltip("The health is meant for this many heroes and changes with the size of the group. 0 = same health for every group.")]
    [Range(0, 4)] public int healthForHeroes;
    public DifficultyHealth difficultyHealth = new DifficultyHealth();
    public BossShieldSet initialShields;
    public BossShieldRules shieldRules = new BossShieldRules();

    [Header("Menu")]
    [Tooltip("The number in the star of the boss information.")]
    [Min(0)] public int rank;
    [Tooltip("Round in which the boss becomes enraged; 0 = never.")]
    [Min(0)] public int enrageRound;
    [Tooltip("From that round on, all attacks rise by this much every round.")]
    [Min(0)] public int enrageAttack = 2;
    [Tooltip("Wide picture for the boss list and the fight on wide screens.")]
    public Texture2D banner;
    [Tooltip("Upright picture behind the boss information.")]
    public Texture2D backdrop;
    [Tooltip("Upright picture of the boss, shown during the fight. Without it, the backdrop is used.")]
    public Texture2D fightPicture;
    [Tooltip("The boss alone, exactly where the fight picture has it. It falls out of the picture when the boss is defeated. Without it, the whole picture falls.")]
    public Texture2D fightFigure;
    [Tooltip("The same for the banner.")]
    public Texture2D bannerFigure;
    [Tooltip("The banner without the boss.")]
    public Texture2D bannerBackdrop;
    [TextArea(3, 10)] public string legend;
    [TextArea(3, 10)] public string tips;
    [TextArea(3, 10)] public string abilities;

    [Header("Fight")]
    public BossAttackSelection attackSelection = BossAttackSelection.OneForAll;
    public List<BossAttack> attacks = new List<BossAttack>();
    [Tooltip("Added to every attack for each difficulty above Advanced.")]
    [Min(0)] public int attackPerDifficulty;
    [Tooltip("States with their own rules, e.g. flying. Changed by an effect.")]
    public List<BossFormData> forms = new List<BossFormData>();
    [Tooltip("The form at the start of the fight. Empty: none.")]
    public string startForm;
    [Tooltip("Heads, tentacles, servants: everything with its own health.")]
    public List<BossPartData> parts = new List<BossPartData>();

    [Tooltip("What the boss remembers during the fight.")]
    public List<BossVariableData> variables = new List<BossVariableData>();

    [Header("Modular Abilities")]
    [SerializeReference] public List<BossTrigger> modularTriggers = new List<BossTrigger>();

    [Header("Displays")]
    [Tooltip("What the fight screen shows of this boss. Variables and parts without a display are listed below its name.")]
    [SerializeReference] public List<BossWidget> widgets = new List<BossWidget>();

    // How many displays fit into a place, also on a phone.
    public static int GetRoom(BossWidgetSlot slot) => slot == BossWidgetSlot.Corner ? 1 : 2;

    // Without a number of heroes, the health is the one for the group the boss is made for.
    public int GetMaxHP(Difficulty difficulty, int heroes = 0) => ScaleHealth(maxHP, difficulty, heroes);

    public int ScaleHealth(int health, Difficulty difficulty, int heroes) =>
        difficultyHealth.Apply(ScaleForHeroes(health, heroes), difficulty);

    public int ScaleForHeroes(int value, int heroes) => healthForHeroes > 0 && heroes > 0 && value > 0
        ? Math.Max(1, (value * heroes + healthForHeroes / 2) / healthForHeroes)
        : value;

    public BossFormData FindForm(string formName) => forms.Find(form => form.name == formName);
    public BossVariableData FindVariable(string variableName) => variables.Find(variable => variable.name == variableName);
    public BossPartData FindPart(string partName) => parts.Find(part => part.name == partName);

    // Every status effect the heroes may receive, i.e. the tokens the players need to have ready.
    public IReadOnlyCollection<StatusEffectType> GetStatusEffects()
    {
        var types = new SortedSet<StatusEffectType>();
        foreach (BossAttack attack in attacks.Concat(forms.SelectMany(form => form.attacks)))
            types.Add(attack.statusEffect);
        foreach (BossEffect effect in AllEffects)
            if (effect is BossStatusPlayersEffect status)
                types.Add(status.statusEffect);
        types.Remove(StatusEffectType.None);
        return types;
    }

    // Including the effects inside other effects.
    public IEnumerable<BossEffect> AllEffects => modularTriggers.Where(trigger => trigger != null)
        .SelectMany(trigger => Flatten(trigger.effects));

    private static IEnumerable<BossEffect> Flatten(IEnumerable<BossEffect> effects) =>
        (effects ?? Array.Empty<BossEffect>()).Where(effect => effect != null)
        .SelectMany(effect => new[] { effect }.Concat(Flatten(effect.Children)));

    private void CheckWidgets(BossNames names)
    {
        for (int i = 0; i < widgets.Count; i++)
        {
            BossWidget widget = widgets[i];
            names.Enter(BossArea.Displays, i);
            if (widget == null)
            {
                names.Report(Texts.Get("Anzeigen"), Texts.Get("Ein Eintrag ist leer."));
                continue;
            }
            names.Owner = string.IsNullOrEmpty(widget.title) ? Texts.Get("Anzeige") : widget.title;
            widget.Check(names);
        }
        names.Enter(BossArea.Displays);
        // Displays with conditions may take turns in the same place.
        foreach (IGrouping<BossWidgetSlot, BossWidget> place in widgets.Where(widget => widget != null && widget.conditions.Count == 0).GroupBy(widget => widget.slot))
            if (place.Count() > GetRoom(place.Key))
                names.Report(Texts.Get("Anzeigen"), Texts.Format($"Am Platz „{BossWords.GetName(place.Key)}“ ist nur Raum für {GetRoom(place.Key)}."));
    }

    // Mistakes in the data, e.g. an ability that refers to a part that does not exist.
    public List<string> FindProblems()
    {
        var names = new BossNames(this);
        FindProblems(names);
        return names.Problems;
    }

    public void FindProblems(BossNames names)
    {
        names.Enter(BossArea.Fight);
        if (!string.IsNullOrEmpty(startForm))
            names.CheckForm(Texts.Get("Startzustand"), startForm);
        foreach (BossPartData part in parts.Where(part => !string.IsNullOrEmpty(part.form)))
            names.CheckForm(part.name, part.form);
        for (int i = 0; i < modularTriggers.Count; i++)
        {
            BossTrigger trigger = modularTriggers[i];
            names.Enter(BossArea.Reactions, i);
            if (trigger == null)
            {
                names.Report(Texts.Get("Reaktionen"), Texts.Get("Ein Eintrag ist leer."));
                continue;
            }
            names.Owner = trigger.triggerName;
            trigger.Check(names);
            foreach (BossCondition condition in trigger.conditions)
                condition?.Check(names);
            foreach (BossEffect effect in Flatten(trigger.effects))
                effect.Check(names);
            if (trigger.effects.Count == 0 || trigger.effects.Contains(null) || trigger.conditions.Contains(null))
                names.Report(trigger.triggerName, Texts.Get("Ein Effekt oder eine Bedingung fehlt."));
        }
        CheckWidgets(names);
    }
}
