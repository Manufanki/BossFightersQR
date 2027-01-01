using System;
using System.Collections.Generic;
using System.Linq;

// Every building block a boss can be made of; CardBlocks adds those of cards. A new class needs one line here to appear in the
// editor and in saved bosses; a test reports a missing one.
public static class BossBlocks
{
    private const string Time = "Zeit";
    private const string Heroes = "Helden";
    private const string Boss = "Boss";
    private const string Values = "Variablen und Zufall";
    private const string AgainstHeroes = "Gegen Helden";
    private const string AtBoss = "Am Boss";
    private const string Shields = "Schilde und Körperteile";
    private const string Combine = "Verbinden";
    private const string Display = "Anzeigen";

    public static readonly IReadOnlyList<BossBlock> All = new[]
    {
        // When
        new BossBlock("round", typeof(BossRoundTrigger), Time, "Runde", "art-hourglass", "{timing}[ {specificRound}] zu Beginn {phase}"),
        new BossBlock("card", typeof(BossCardPlayedTrigger), Heroes, "Held spielt eine Karte", "art-effect-pile", "ein Held {kind} spielt"),
        new BossBlock("hit", typeof(BossHitReactionTrigger), Heroes, "Boss wird getroffen", "art-type-melee", "ein Treffer ({damageType}) mindestens {hitThreshold} Schaden macht"),
        new BossBlock("heroHurt", typeof(BossHeroHurtTrigger), Heroes, "Held wird verletzt", "art-claw", "ein Held durch einen Angriff Leben verliert"),
        new BossBlock("health", typeof(BossHealthTrigger), Boss, "Leben fallen", "art-heart", "die Leben auf {hpAtOrBelow} {unit} fallen"),
        new BossBlock("defeated", typeof(BossDefeatedTrigger), Boss, "Boss hat keine Leben mehr", "art-skull", "der Boss keine Leben mehr hat"),
        new BossBlock("form", typeof(BossFormTrigger), Boss, "Zustand beginnt", "art-effect-turn", "der Zustand {form} beginnt"),
        new BossBlock("shieldBroken", typeof(BossShieldBrokenTrigger), Shields, "Schild zerbricht", "art-effect-protection", "das {shieldType} zerbricht"),
        new BossBlock("markedShield", typeof(BossMarkedShieldTrigger), Shields, "Schild mit Zeichen zerbricht", "art-effect-special", "ein Schild mit dem Zeichen {mark} zerbricht"),
        new BossBlock("part", typeof(BossPartTrigger), Shields, "Körperteil getroffen oder besiegt", "art-claw", "{part} {moment} wird"),
        new BossBlock("variable", typeof(BossVariableTrigger), Values, "Variable erreicht einen Wert", "art-gem", "{variable} {direction}[ {reaches}]"),

        // Only if
        new BossBlock("compare", typeof(BossCompareCondition), Values, "Werte vergleichen", "art-gem", "{value} {comparison} {other}[ und {upTo}]"),
        new BossBlock("chance", typeof(BossChanceCondition), Values, "Zufall", "art-effect-special", "der Zufall es will, zu {percent} Prozent"),
        new BossBlock("rounds", typeof(BossRoundCondition), Time, "Bestimmte Runden", "art-hourglass", "Runde {from} bis {to} läuft"),
        new BossBlock("bossHealth", typeof(BossHealthCondition), Boss, "Leben des Bosses", "art-heart", "der Boss {fromPercent} bis {toPercent} Prozent seiner Leben hat"),
        new BossBlock("inForm", typeof(BossFormCondition), Boss, "Zustand", "art-effect-turn", "der Zustand {form} {isNot}"),
        new BossBlock("difficulty", typeof(BossDifficultyCondition), Boss, "Schwierigkeitsgrad", "art-difficulty-3", "der Schwierigkeitsgrad {from} bis {to} ist"),
        new BossBlock("shieldCount", typeof(BossShieldCondition), Shields, "Zahl der Schilde", "art-effect-protection", "{atLeast} bis {atMost} Schilde stehen"),
        new BossBlock("partStands", typeof(BossPartCondition), Shields, "Körperteil steht", "art-claw", "{part} {isDefeated}"),
        new BossBlock("partCount", typeof(BossPartCountCondition), Shields, "Zahl der Körperteile", "art-claw", "{atLeast} bis {atMost} Körperteile stehen"),
        new BossBlock("heroMarked", typeof(BossActiveHeroMarkedCondition), Heroes, "Held trägt das Zeichen", "art-skull", "der Held am Zug das Zeichen des Bosses {isNot}"),
        new BossBlock("players", typeof(BossPlayerCountCondition), Heroes, "Zahl der Helden", "art-hero-dwarf", "{atLeast} bis {atMost} Helden mitspielen"),

        // Then
        new BossBlock("damage", typeof(BossDamagePlayersEffect), AgainstHeroes, "Schaden", "art-claw", "{damage} Schaden für {targetMode}"),
        new BossBlock("status", typeof(BossStatusPlayersEffect), AgainstHeroes, "Statuseffekt", "art-status-poison", "{tokens} mal {statusEffect} für {targetMode}"),
        new BossBlock("cards", typeof(BossCardsEffect), AgainstHeroes, "Karten", "art-effect-draw", "für {targetMode}: {action}[, {cards} Karten]"),
        new BossBlock("weaken", typeof(BossWeakenHeroesEffect), AgainstHeroes, "Angriffe schwächen", "art-type-melee", "Angriffe um {amount} schwächer für {targetMode}"),
        new BossBlock("threaten", typeof(BossThreatenEffect), AgainstHeroes, "Angriff planen", "art-skull", "Angriff planen gegen {targetMode}"),
        new BossBlock("mark", typeof(BossMarkHeroEffect), AgainstHeroes, "Zeichen geben", "art-effect-next", "{mark} geht an {targetMode}"),
        new BossBlock("heal", typeof(BossHealEffect), AtBoss, "Boss heilen", "art-heart", "Boss heilt {amount} Leben"),
        new BossBlock("loseHealth", typeof(BossLoseHealthEffect), AtBoss, "Boss verliert Leben", "art-skull", "Boss verliert {amount} Leben"),
        new BossBlock("attackUp", typeof(BossAttackUpEffect), AtBoss, "Angriffe stärken", "art-claw", "Angriffe um {amount} stärker gegen {targetMode}"),
        new BossBlock("attackDown", typeof(BossAttackDownEffect), AtBoss, "Angriffe senken", "art-effect-cleanse", "Angriffe um {amount} schwächer"),
        new BossBlock("attackNow", typeof(BossAttackNowEffect), AtBoss, "Sofort angreifen", "art-effect-lightning", "Boss greift sofort an"),
        new BossBlock("enterForm", typeof(BossEnterFormEffect), AtBoss, "Zustand wechseln", "art-effect-turn", "Boss wechselt in den Zustand {form}"),
        new BossBlock("poison", typeof(BossPoisonEffect), AtBoss, "Boss vergiften", "art-status-poison", "Boss erhält {tokens} Giftmarker"),
        new BossBlock("reducePoison", typeof(BossReducePoisonEffect), AtBoss, "Gift abbauen", "art-effect-cleanse", "Boss verliert {tokens} Giftmarker"),
        new BossBlock("clearPoison", typeof(BossClearPoisonEffect), AtBoss, "Gift entfernen", "art-effect-cleanse", "Boss verliert alle Giftmarker"),
        new BossBlock("secret", typeof(BossSecretEffect), AtBoss, "Etwas verbergen", "art-qr", "Boss {reveals} {secret}"),
        new BossBlock("shieldChange", typeof(BossShieldChangeEffect), Shields, "Schilde ändern", "art-effect-protection", "{shields} {change} {amount}"),
        new BossBlock("shieldUp", typeof(BossShieldUpEffect), Shields, "Ein Schild stärken", "art-effect-protection", "{shieldType} plus {amount}"),
        new BossBlock("changePart", typeof(BossPartEffect), Shields, "Körperteil ändern", "art-claw", "{part} {change}[ {amount} Leben]"),
        new BossBlock("changeGuard", typeof(BossChangeGuardEffect), Shields, "Beschützer wechseln", "art-effect-repeat", "ein anderer Beschützer tritt vor"),
        new BossBlock("changeVariable", typeof(BossVariableEffect), Combine, "Variable ändern", "art-gem", "{variable} {change}[ {amount}]"),
        new BossBlock("choice", typeof(BossChoiceEffect), Combine, "Entscheidung der Helden", "art-effect-next", "Entscheidung für {targetMode}: {question}"),
        new BossBlock("random", typeof(BossRandomEffect), Combine, "Zufälliger Ausgang", "art-effect-special", "eines davon passiert zufällig"),
        new BossBlock("instruction", typeof(BossInstructionEffect), Combine, "Anweisung am Tisch", "art-effect-pile", "Anweisung: {text}"),

        // Displays
        new BossBlock("bar", typeof(BossBarWidget), Display, "Balken", "art-heart", "Balken für {value}"),
        new BossBlock("steps", typeof(BossStepsWidget), Display, "Stufen", "art-effect-lightning", "{steps} Stufen für {value}"),
        new BossBlock("parts", typeof(BossPartsWidget), Display, "Körperteile", "art-claw", "Körperteile nebeneinander"),
        new BossBlock("countdown", typeof(BossCountdownWidget), Display, "Countdown", "art-hourglass", "Countdown für {value}")
    };

    private static readonly Dictionary<Type, BossBlock> ByType = All.Concat(CardBlocks.All).ToDictionary(block => block.Type);

    public static BossBlock Find(Type type) => ByType.TryGetValue(type, out BossBlock block) ? block : null;
    public static BossBlock Of(object part) => part == null ? null : Find(part.GetType());

    // The same id may stand for a trigger and an effect, so the place decides.
    public static BossBlock Find(string id, Type baseType) => ByType.Values.FirstOrDefault(block => block.Id == id && baseType.IsAssignableFrom(block.Type));
    public static IEnumerable<BossBlock> Kinds(Type baseType) => ByType.Values.Where(block => baseType.IsAssignableFrom(block.Type));
}
