using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Special card rules, abilities of upgraded heroes, status tokens and curses. Cards come from
// the project wherever their data matters.
public class SpecialRuleTests
{
    private static EffectValue Value(int amount) => new EffectValue { constant = amount };
    private static CardEffect Attack(int amount, DamageType type = DamageType.Magic) => new AttackCardEffect { damageType = type, damage = Value(amount) };
    private static CardEffect Support(int amount, DamageType type = DamageType.Magic) => new SupportCardEffect { damageType = type, damage = Value(amount) };
    private static CardEffect Protection(int amount) => new ProtectionCardEffect { protection = Value(amount) };
    private static CardEffect[] Card(params CardEffect[] effects) => effects;

    private static CardEffect[] Real(string name) => AssetDatabase.FindAssets("t:CardData").Select(AssetDatabase.GUIDToAssetPath)
        .Select(AssetDatabase.LoadAssetAtPath<CardData>).Single(card => card.cardName == name).effects.ToArray();

    private static CurseCardData Curse(CurseRule rule, StatusEffectType token, int amount,
        CurseDuration duration = CurseDuration.UntilEndOfActionPhase, CardKind cards = CardKind.Any)
    {
        var curse = ScriptableObject.CreateInstance<CurseCardData>();
        curse.cardName = "Fluch";
        curse.description = "Text";
        curse.stars = 1;
        curse.rule = rule;
        curse.token = token;
        curse.amount = amount;
        curse.duration = duration;
        curse.handCards = cards;
        return curse;
    }

    private static void FinishPhase(GameFixture game, GamePhase phase, int round = 1)
    {
        game.AdvanceTo(phase, round);
        game.Game.DismissPhasePopup();
        game.DismissMessages();
    }

    private static BossRoundTrigger Recurring(int damage) => new BossRoundTrigger
    {
        phase = GamePhase.Attack,
        effects = { new BossDamagePlayersEffect { damage = new BossEffectValue { constant = damage } } }
    };

    // ---- Changes to the next card

    [TestCase(DamageType.Magic, 7)]
    [TestCase(DamageType.Ranged, 4)]
    public void KettenblitzRaisesOnlyAMagicAttack(DamageType next, int expected)
    {
        using var game = new GameFixture(cards: new[] { Real("Kettenblitz"), Card(Attack(4, next)) });
        game.StartActionPhase();
        game.Play(0);
        int before = game.Boss.CurrentHP;
        game.Play(1);
        Assert.That(before - game.Boss.CurrentHP, Is.EqualTo(expected));

        before = game.Boss.CurrentHP;
        game.Play(1);
        Assert.That(before - game.Boss.CurrentHP, Is.EqualTo(4), "Only the next card counts.");
    }

    [Test]
    public void ItemsDoNotUseUpTheChange()
    {
        using var game = new GameFixture(cards: new[] { Real("Kettenblitz"), Card(new DrawCardEffect()), Card(Attack(4)) });
        game.Card(1).isItem = true;
        game.StartActionPhase();
        game.Play(0);
        game.Play(1);
        int before = game.Boss.CurrentHP;
        game.Play(2);
        Assert.That(before - game.Boss.CurrentHP, Is.EqualTo(7));
    }

    [Test]
    public void LichtpfeileGiveTheNextRangedAttackALightning()
    {
        using var game = new GameFixture(cards: new[] { Real("Lichtpfeile"), Card(Attack(1, DamageType.Ranged)) });
        game.StartActionPhase();
        game.Play(0);
        game.Play(1);
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(2)));
        Assert.That(game.Player(2).ActionsRemaining, Is.EqualTo(3));
    }

    [Test]
    public void SchwelendeKeuleRaisesTheNextProtection()
    {
        using var game = new GameFixture(bossDamage: 10, cards: new[] { Real("Schwelende Keule"), Card(Protection(2)) });
        game.StartActionPhase();
        game.Play(0);
        game.Play(1);
        game.ChoosePlayer(3);
        Assert.That(game.Boss.GetPlannedAttack(game.Player(3)).Damage, Is.EqualTo(5));
    }

    [Test]
    public void AstraleLinseRepeatsTheWholeCardForOneAction()
    {
        using var game = new GameFixture(cards: new[] { Real("Astrale Linse"), Card(Attack(3), Attack(2, DamageType.True)) });
        game.StartActionPhase();
        game.Play(0);
        game.Play(1);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(40));
        Assert.That(game.Player(1).ActionsRemaining, Is.EqualTo(2));
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(2)));
    }

    [Test]
    public void AmulettRepeatsTheLastAttackCard()
    {
        using var game = new GameFixture(cards: new[] { Real("Amulett der Zeit"), Card(Attack(6)), Card(new DrawCardEffect()) });
        game.StartActionPhase();
        game.Play(0);
        Assert.That(game.LastMessage, Does.Contain("noch keine Karte"));
        game.Play(1);
        game.Play(2);
        game.Play(0);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(38));
    }

    [Test]
    public void PhoenixHealsByTheStrengthOfTheAttack()
    {
        using var game = new GameFixture(cards: new[] { Real("Phönix-Eule"), Card(Attack(6)) }, trackHeroes: true);
        game.StartActionPhase();
        game.Player(3).SetHealth(10);
        game.Play(0);
        game.Play(1);
        game.ChoosePlayer(3);
        Assert.That(game.Player(3).Health, Is.EqualTo(16));
    }

    // ---- Poison, boss attacks, shields

    [Test]
    public void PoisonCardsUseTheTokensOfTheBoss()
    {
        using var game = new GameFixture(cards: new[] { Real("Stab der Vergiftung"), Real("Toxikum"), Real("Giftexplosion") });
        game.StartActionPhase();
        game.Boss.AddPoisonTokens(2);
        game.Play(0);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(48));
        game.Play(1);
        Assert.That(game.Boss.PoisonDamage, Is.EqualTo(4));
        game.Play(2);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(36));
        Assert.That(game.Boss.PoisonTokens, Is.Zero);
    }

    [Test]
    public void EruptionWeakensOnlyTheNextRound()
    {
        using var game = new GameFixture(playerCount: 1, actionsPerPlayer: 1, bossDamage: 5,
            cards: new[] { Real("Magische Eruption"), Card(Attack(1)) });
        game.StartActionPhase();
        game.Play(0);
        Assert.That(game.Boss.PlannedAttacks.Single().Damage, Is.EqualTo(5));
        game.StartActionPhase(1, 2);
        Assert.That(game.Boss.PlannedAttacks.Single().Damage, Is.EqualTo(2));
        game.Play(1);
        game.StartActionPhase(1, 3);
        Assert.That(game.Boss.PlannedAttacks.Single().Damage, Is.EqualTo(5));
    }

    [Test]
    public void RitterlicherBeistandTakesOverTheAttackOfAnotherHero()
    {
        using var game = new GameFixture(cards: new[] { Real("Ritterlicher Beistand") });
        game.StartActionPhase();
        PlannedBossAttack other = game.Boss.GetPlannedAttack(game.Player(2));
        game.Play(0);
        game.ClickPlayer(1);
        Assert.That(game.Game.Dialogs.IsSelectingPlayer, Is.True, "The own attack cannot be chosen.");
        game.ChoosePlayer(2);
        Assert.That(game.Boss.GetPlannedAttack(game.Player(1)), Is.SameAs(other));
        Assert.That(game.Boss.GetPlannedAttack(game.Player(2)), Is.Null);
        Assert.That(game.Boss.PlannedAttacks.Count, Is.EqualTo(2));
    }

    [TestCase(false, 50)]
    [TestCase(true, 40)]
    public void ArkanfalterDoesNotCauseTheShieldEffect(bool isArkanfalter, int expectedHP)
    {
        var trigger = new BossShieldBrokenTrigger { shieldType = ShieldType.Magic, effects = { new BossHealEffect { amount = new BossEffectValue { constant = 99 } } } };
        using var game = new GameFixture(bossHP: 50, shield: 3, triggers: new BossTrigger[] { trigger },
            cards: new[] { isArkanfalter ? Real("Arkanfalter") : Card(Attack(3)) });
        game.StartActionPhase();
        game.Boss.LoseHP(10);
        game.Play(0);
        Assert.That(game.Boss.GetShield(ShieldType.Magic), Is.Zero);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(expectedHP));
    }

    // ---- Recurring abilities

    [Test]
    public void AntiBossPreventsOneRecurringAbility()
    {
        using var game = new GameFixture(playerCount: 1, actionsPerPlayer: 1, bossDamage: 0, trackHeroes: true,
            triggers: new BossTrigger[] { Recurring(3) }, cards: new[] { Real("Anti-Boss-3000"), Card(Attack(1)) });
        int full = game.Player(1).Health;
        game.StartActionPhase();
        game.Play(0);
        FinishPhase(game, GamePhase.Attack);
        Assert.That(game.Player(1).Health, Is.EqualTo(full));
        game.StartActionPhase(1, 2);
        game.Play(1);
        FinishPhase(game, GamePhase.Attack, 2);
        Assert.That(game.Player(1).Health, Is.EqualTo(full - 3));
    }

    [Test]
    public void FluchDesRabenProtectsOnlyItsHero()
    {
        using var game = new GameFixture(playerCount: 2, actionsPerPlayer: 1, bossDamage: 0, trackHeroes: true,
            triggers: new BossTrigger[] { Recurring(3) }, cards: new[] { Real("Fluch des Raben"), Card(Attack(1)) });
        int full = game.Player(1).Health;
        game.StartActionPhase();
        game.Play(0);
        game.Play(1);
        FinishPhase(game, GamePhase.Attack);
        Assert.That(game.Game.Dialogs.IsChoosing, Is.True);
        Assert.That(game.Player(2).Health, Is.EqualTo(full), "The ability waits for the answer.");
        game.Choose("Ja");
        Assert.That(game.Player(1).Health, Is.EqualTo(full));
        Assert.That(game.Player(2).Health, Is.EqualTo(full - 3));
        Assert.That(game.Player(1).HasWard(Ward.RecurringAbility), Is.False);
    }

    [TestCase("Ja", 0)]
    [TestCase("Nein", 5)]
    public void TraenePreventsALossOfHealth(string answer, int expectedLoss)
    {
        using var game = new GameFixture(playerCount: 1, actionsPerPlayer: 1, bossDamage: 5, trackHeroes: true, cards: new[] { Real("Träne des Mitleids") });
        int full = game.Player(1).Health;
        game.StartActionPhase();
        game.Play(0);
        FinishPhase(game, GamePhase.Attack);
        game.Choose(answer);
        Assert.That(game.Player(1).Health, Is.EqualTo(full - expectedLoss));
        Assert.That(game.Player(1).HasWard(Ward.HealthLoss), Is.EqualTo(answer == "Nein"));
    }

    // ---- Cards from the pile

    [Test]
    public void WunderlampePlaysThreeCardsOfOneHero()
    {
        using var game = new GameFixture(cards: new[] { Real("Wunderlampe"), Card(Attack(1)) });
        game.StartActionPhase();
        game.Play(0);
        game.ChoosePlayer(3);
        for (int i = 0; i < 3; i++)
        {
            Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(3)));
            game.Play(1);
        }
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(2)));
        Assert.That(game.Player(1).ActionsRemaining, Is.EqualTo(2));
        Assert.That(game.Player(3).ActionsRemaining, Is.EqualTo(3));
    }

    [Test]
    public void GluecksbringerIgnoresLightning()
    {
        using var game = new GameFixture(cards: new[] { Real("Glücksbringer"), Card(new LightningCardEffect()) });
        game.StartActionPhase();
        game.Play(0);
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(1)));
        game.Play(1);
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(2)));
        Assert.That(game.Player(1).ActionsRemaining, Is.EqualTo(2));
    }

    // ---- Conditions and tokens

    [TestCase(15, 18)]
    [TestCase(14, 14)]
    public void SchulterrammeHealsOnlyHealthyTrolls(int health, int expected)
    {
        using var game = new GameFixture(cards: new[] { Real("Schulterramme") }, trackHeroes: true);
        game.StartActionPhase();
        game.Player(1).SetHealth(health);
        game.Play(0);
        Assert.That(game.Player(1).Health, Is.EqualTo(expected));
    }

    [Test]
    public void WithoutTrackingTheAppAsksForTheHealth()
    {
        using var game = new GameFixture(cards: new[] { Real("Knochenkeule") });
        game.StartActionPhase();
        game.Play(0);
        game.Choose("Nein");
        Assert.That(game.LastMessage, Does.Contain("15"), "No draw instruction follows.");
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(2)));
    }

    [TestCase(8, 0)]
    [TestCase(9, 4)]
    public void RuneDerRacheHurtsAfterAStrongAttack(int bossDamage, int expectedLoss)
    {
        using var game = new GameFixture(bossDamage: bossDamage, cards: new[] { Real("Rune der Rache") }, trackHeroes: true);
        game.StartActionPhase();
        int before = game.Player(1).Health;
        game.Play(0);
        Assert.That(before - game.Player(1).Health, Is.EqualTo(expectedLoss));
    }

    [Test]
    public void ThePlayerChoosesWhichTokensToRemove()
    {
        using var game = new GameFixture(cards: new[] { Real("Medizintasche") }, trackHeroes: true);
        game.StartActionPhase();
        game.Player(1).SetTokens(StatusEffectType.Poison, 2);
        game.Player(1).SetTokens(StatusEffectType.Fire, 1);
        game.Play(0);
        game.Choose("Feuer");
        Assert.That(game.Player(1).GetTokens(StatusEffectType.Fire), Is.Zero);
        Assert.That(game.Player(1).GetTokens(StatusEffectType.Poison), Is.EqualTo(1));
        Assert.That(game.Game.HasPendingSteps, Is.False);
    }

    [Test]
    public void FireCostsACardOrHealthForEveryToken()
    {
        using var game = new GameFixture(playerCount: 1, actionsPerPlayer: 1, bossDamage: 0, trackHeroes: true, cards: new[] { Card(Attack(1)) });
        game.StartActionPhase();
        game.Player(1).SetTokens(StatusEffectType.Fire, 2);
        int before = game.Player(1).Health;
        game.Play(0);
        FinishPhase(game, GamePhase.Status);
        game.Choose("Karte entfernen");
        game.Choose("2 Leben verlieren");
        Assert.That(before - game.Player(1).Health, Is.EqualTo(2));
        Assert.That(game.Player(1).GetTokens(StatusEffectType.Fire), Is.EqualTo(2));
    }

    [Test]
    public void OnlyHandCardsRemovePanic()
    {
        using var game = new GameFixture(playerCount: 1, cards: new[] { Card(Attack(1)), Real("Glücksbringer") }, trackHeroes: true);
        game.Card(1).isItem = true;
        game.StartActionPhase();
        game.Player(1).SetTokens(StatusEffectType.Panic, 2);
        game.Play(1);
        game.Play(0);
        Assert.That(game.Player(1).GetTokens(StatusEffectType.Panic), Is.EqualTo(2));
        game.Play(0);
        Assert.That(game.Player(1).GetTokens(StatusEffectType.Panic), Is.EqualTo(1));
    }

    [Test]
    public void ParalysisIsMentionedWhenDrawing()
    {
        using var game = new GameFixture(playerCount: 1, actionsPerPlayer: 1, bossDamage: 0, trackHeroes: true, cards: new[] { Card(Attack(1)) });
        game.StartActionPhase();
        game.Player(1).SetTokens(StatusEffectType.Paralysis, 2);
        game.Play(0);
        game.AdvanceTo(GamePhase.DrawCards);
        game.Game.DismissPhasePopup();
        Assert.That(game.LastMessage, Does.Contain("um 2 kleiner"));
    }

    // ---- Abilities

    private static GameFixture Upgraded(HeroType hero, ClassType heroClass, int shield, int bossDamage, params CardEffect[][] cards)
    {
        var game = new GameFixture(shield: shield, bossDamage: bossDamage, cards: cards, trackHeroes: true, hero: hero, heroClass: heroClass,
            triggers: new BossTrigger[] { new BossShieldBrokenTrigger { shieldType = ShieldType.Magic, effects = { new BossHealEffect { amount = new BossEffectValue { constant = 5 } } } } });
        game.StartActionPhase();
        game.Player(1).IsHeroUpgraded = true;
        game.Player(1).IsClassUpgraded = true;
        game.Boss.LoseHP(10);
        return game;
    }

    [Test]
    public void WarriorIgnoresTheShieldEffectWithTheFirstAttack()
    {
        using GameFixture game = Upgraded(HeroType.All, ClassType.Warrior, 3, 5, Card(Attack(3)));
        game.Play(0);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(40));
    }

    [Test]
    public void RogueSupportsWithoutAnAttack()
    {
        using GameFixture game = Upgraded(HeroType.All, ClassType.Rogue, 0, 5, Card(Support(3)));
        game.Play(0);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(37));
        game.Play(0);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(37), "Player 2 has no upgrade.");
    }

    [Test]
    public void DruidGetsALightningOnlyOnTheFirstProtection()
    {
        using GameFixture game = Upgraded(HeroType.All, ClassType.Druid, 0, 50, Card(Protection(1)));
        game.Play(0);
        game.ChoosePlayer(1);
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(1)));
        game.Play(0);
        game.ChoosePlayer(1);
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(2)));
    }

    [Test]
    public void MageMayDrawAfterLosingHealth()
    {
        using GameFixture game = Upgraded(HeroType.All, ClassType.Mage, 0, 5,
            Card(new HealCardEffect { healing = Value(-1), targetMode = TargetMode.ActivePlayer }));
        game.Play(0);
        Assert.That(game.LastMessage, Does.Contain("1 Karte ziehen"));
    }

    [Test]
    public void ElfSupportsMoreAfterAnOwnAttackOfTheSameType()
    {
        using GameFixture game = Upgraded(HeroType.Elf, ClassType.All, 0, 5,
            Card(Attack(1), Support(3), Support(3, DamageType.Ranged)));
        game.Play(0);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(34));
    }

    [Test]
    public void HalflingHurtsTheBossByBreakingAShield()
    {
        using GameFixture game = Upgraded(HeroType.Halfing, ClassType.All, 3, 5, Card(Attack(3, DamageType.Melee)));
        game.Play(0);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(36));
    }

    [Test]
    public void TrollPlaysAnotherCardOncePerTurn()
    {
        using GameFixture game = Upgraded(HeroType.Troll, ClassType.All, 0, 5, Card(Attack(2)));
        game.Play(0);
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(1)));
        game.Play(0);
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(2)));
        Assert.That(game.Player(1).ActionsRemaining, Is.EqualTo(2));
    }

    [TestCase("Ja", 1)]
    [TestCase("Nein", 2)]
    public void DwarfMayAttackAfterBlockingAnAttack(string answer, int nextPlayer)
    {
        using GameFixture game = Upgraded(HeroType.Dwarf, ClassType.All, 0, 5, Card(Protection(5)));
        game.Play(0);
        game.ChoosePlayer(2);
        game.Choose(answer);
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(nextPlayer)));
    }

    // ---- Curses

    private static GameFixture Cursed(params CurseCardData[] curses)
    {
        var game = new GameFixture(playerCount: 1, bossDamage: 5, trackHeroes: true, cards: new[] { Card(Attack(1)), Card(Protection(1)) }, curses: curses);
        game.AdvanceTo(GamePhase.Action);
        game.Game.Heroes.AddTokens(game.Player(1), StatusEffectType.Curse, 1);
        game.ClickPlayer(1);
        Assert.That(game.Player(1).HiddenCurses, Is.Zero);
        game.DismissMessages();
        return game;
    }

    [Test]
    public void ACurseHurtsForEveryMatchingHandCardUntilThePhaseEnds()
    {
        using GameFixture game = Cursed(Curse(CurseRule.ForEachHandCard, StatusEffectType.None, 2, cards: CardKind.Attack));
        int full = game.Player(1).Health;
        game.Play(0);
        Assert.That(game.Player(1).Health, Is.EqualTo(full - 2));
        game.Play(1);
        game.ChoosePlayer(1);
        Assert.That(game.Player(1).Health, Is.EqualTo(full - 2));
        Assert.That(game.Player(1).Curses.Count, Is.EqualTo(1));
        game.Play(1);
        game.ChoosePlayer(1);
        Assert.That(game.Player(1).Curses, Is.Empty);
    }

    [Test]
    public void AnInstantCurseWorksOnce()
    {
        using GameFixture game = Cursed(Curse(CurseRule.WhenRevealed, StatusEffectType.Paralysis, 2, CurseDuration.Immediate));
        Assert.That(game.Player(1).GetTokens(StatusEffectType.Paralysis), Is.EqualTo(2));
        Assert.That(game.Player(1).Curses, Is.Empty);
    }

    [Test]
    public void APermanentCurseReactsToBossAttacks()
    {
        using GameFixture game = Cursed(Curse(CurseRule.WhenHurtByBossAttack, StatusEffectType.Panic, 1, CurseDuration.UntilEndOfFight));
        game.FinishActionPhase(0);
        FinishPhase(game, GamePhase.Attack);
        Assert.That(game.Player(1).GetTokens(StatusEffectType.Panic), Is.EqualTo(1));
        Assert.That(game.Player(1).Curses.Count, Is.EqualTo(1));
    }

    [Test]
    public void FluchbrecherRemovesACurse()
    {
        using var game = new GameFixture(cards: new[] { Real("Fluchbrecher") }, trackHeroes: true);
        game.StartActionPhase();
        game.Player(2).AddCurse(Curse(CurseRule.LowersHandLimit, StatusEffectType.None, 1, CurseDuration.UntilEndOfFight));
        Assert.That(game.Player(2).HandLimitReduction, Is.EqualTo(1));
        game.Play(0);
        game.ChoosePlayer(2);
        Assert.That(game.Player(2).Curses, Is.Empty);
    }

    [TestCase(0, 17)]
    [TestCase(2, 17)]
    [TestCase(3, 22)]
    [TestCase(4, 27)]
    public void ThePileGrowsWithTheRankOfTheBoss(int rank, int expected)
    {
        ReferenceCardDatabase database =
            AssetDatabase.LoadAssetAtPath<ReferenceCardDatabase>("Assets/Resources/ReferenceCards/_ReferenceCardDatabase.asset");
        var deck = new CurseDeck(database.Curses, CurseDeck.GetHighestStars(rank), new SystemRandom(1));
        var drawn = new List<CurseCardData>();
        for (CurseCardData curse = deck.Draw(); curse != null; curse = deck.Draw())
            drawn.Add(curse);
        Assert.That(drawn.Count, Is.EqualTo(expected));

        deck.Discard(drawn[0]);
        Assert.That(deck.Draw(), Is.SameAs(drawn[0]), "The discard pile is shuffled in again.");
    }
}
