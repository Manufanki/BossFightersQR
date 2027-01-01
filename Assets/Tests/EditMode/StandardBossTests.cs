using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// The bosses of the project: their data is complete, and whole fights against them reach an end.
public class StandardBossTests
{
    private const int LongestFight = 30;
    private static readonly int[] Seeds = { 1, 2, 3 };

    private static IEnumerable<string> BossPaths() =>
        AssetDatabase.FindAssets("t:BossData").Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal);

    [Test]
    public void TheDataIsComplete([ValueSource(nameof(BossPaths))] string path)
    {
        BossData boss = AssetDatabase.LoadAssetAtPath<BossData>(path);

        Assert.That(boss.FindProblems(), Is.Empty);
        Assert.That(boss.attacks, Is.Not.Empty);
        Assert.That(new[] { boss.bossName, boss.legend, boss.tips, boss.abilities }, Has.None.Empty);
        Assert.That(boss.banner != null && boss.backdrop != null, Is.True);
        Assert.That(boss.modularTriggers.Where(trigger => !trigger.silent).Select(trigger => trigger.popupText), Has.None.Empty);
        // Every mark the players may see needs an ability that says what it does.
        IEnumerable<ShieldMark> marks = boss.forms.SelectMany(form => form.shieldRules.marks).Concat(boss.shieldRules.marks).Distinct();
        Assert.That(marks, Is.SubsetOf(boss.modularTriggers.OfType<BossMarkedShieldTrigger>().Select(trigger => trigger.mark)));
    }

    [Test]
    public void TheCampaignHasTenBossesInOrder()
    {
        var library = AssetDatabase.LoadAssetAtPath<CampaignLibrary>("Assets/Resources/Campaigns/_CampaignLibrary.asset");
        CampaignData campaign = library.campaigns.Single(entry => entry.bosses.Count == 10);
        Assert.That(campaign.bosses.Select(entry => entry.boss.rank), Is.EqualTo(Enumerable.Range(1, 10)));
    }

    [Test]
    public void EveryStandardBossHasItsOwnPictures()
    {
        BossData[] bosses = BossPaths().Where(path => path.StartsWith("Assets/Resources/Bosses/", StringComparison.Ordinal))
            .Select(AssetDatabase.LoadAssetAtPath<BossData>).ToArray();
        Assert.That(bosses.Select(boss => boss.fightPicture), Has.None.Null.And.Unique);
        Assert.That(bosses.Select(boss => boss.banner), Is.Unique);
        Assert.That(bosses.Select(boss => boss.backdrop), Is.Unique);

        // The boss alone has to match the picture it falls out of. The test boss has none.
        foreach (BossData boss in bosses.Where(boss => boss.name != "NewBoss"))
        {
            Assert.That(boss.fightFigure.texelSize, Is.EqualTo(boss.fightPicture.texelSize), boss.name);
            Assert.That(boss.bannerFigure.texelSize, Is.EqualTo(boss.banner.texelSize), boss.name);
            Assert.That(boss.bannerBackdrop.texelSize, Is.EqualTo(boss.banner.texelSize), boss.name);
        }
    }

    // Random cards, answers and targets. Nothing may block the fight, whoever wins.
    [Test]
    public void AFightReachesItsEnd([ValueSource(nameof(BossPaths))] string path, [Values(1, 2, 4, 7)] int heroes,
        [Values] bool trackHeroes, [Values] Difficulty difficulty)
    {
        foreach (int seed in Seeds)
            Play(AssetDatabase.LoadAssetAtPath<BossData>(path), heroes, trackHeroes, difficulty, seed);
    }

    public static GameSession Play(BossData boss, int heroes, bool trackHeroes, Difficulty difficulty, int seed, int extraPower = 0)
    {
        var random = new SystemRandom(seed);
        List<CardData> cards = CreateCards(extraPower);
        var game = new GameSession(new GameSetup
        {
            Boss = boss,
            Difficulty = difficulty,
            Players = Enumerable.Range(1, heroes).Select(number => CreatePlayer(number, extraPower)).ToList(),
            Cards = cards,
            TrackHeroes = trackHeroes,
            Random = random
        });
        game.Dialogs.OnMessagePopupRequested += (title, message) =>
        {
            Assert.That(title, Is.Not.Empty);
            Assert.That(message, Is.Not.Empty, title);
        };
        game.Start();

        for (int step = 0; step < 20000 && !game.IsGameOver; step++)
        {
            GameDialogs dialogs = game.Dialogs;
            // Without tracking, only the players can give up.
            if (game.Round > LongestFight)
                game.ReportDefeat();
            else if (dialogs.IsStartPlayerSelectionActive || dialogs.IsSelectingPlayer)
                game.HandlePlayerPanelClicked(game.Players[random.Range(0, heroes)]);
            else if (dialogs.IsChoosing)
                game.ChooseOption(random.Range(0, dialogs.ActiveOptions.Count));
            else if (dialogs.HasActiveMessagePopup)
                game.DismissMessagePopup();
            else if (dialogs.HasActivePhasePopup)
                game.DismissPhasePopup();
            else if (game.CanScanCard && game.CurrentPlayer.HasActionsRemaining)
                game.UseCardByQrId(cards[random.Range(0, cards.Count)].qrId);
            else
                game.Tick();
        }
        foreach (CardData card in cards)
            UnityEngine.Object.DestroyImmediate(card);
        Assert.That(game.IsGameOver, Is.True,
            $"Stuck in {game.CurrentPhase}, round {game.Round}, seed {seed}, boss {game.Boss.CurrentHP}/{game.Boss.MaxHP}");
        return game;
    }

    private static Player CreatePlayer(int number, int extraPower)
    {
        var player = new Player(number);
        player.SetMaxHealth(Player.DefaultMaxHealth + 4 * extraPower);
        return player;
    }

    private static List<CardData> CreateCards(int extraPower)
    {
        EffectValue Value(int amount) => new EffectValue { constant = amount + extraPower };
        CardEffect Attack(DamageType type, int amount) => new AttackCardEffect { damageType = type, damage = Value(amount) };
        CardEffect[][] cards =
        {
            new[] { Attack(DamageType.Melee, 7) }, new[] { Attack(DamageType.Ranged, 7) }, new[] { Attack(DamageType.Magic, 7) },
            new[] { Attack(DamageType.Melee, 5), new LightningCardEffect() }, new[] { Attack(DamageType.Ranged, 9) },
            new[] { Attack(DamageType.Magic, 5), new LightningCardEffect() },
            new CardEffect[] { new SupportCardEffect { damageType = DamageType.Melee, damage = Value(5) } },
            new CardEffect[] { new SupportCardEffect { damageType = DamageType.Magic, damage = Value(5) } },
            new CardEffect[] { new HealCardEffect { targetMode = TargetMode.OnePlayer, healing = Value(5) } },
            new CardEffect[] { new ProtectionCardEffect { targetMode = TargetMode.AllPlayers, protection = Value(4) } }
        };
        return cards.Select((effects, index) =>
        {
            CardData card = ScriptableObject.CreateInstance<CardData>();
            card.cardName = card.qrId = $"sim-{index}";
            card.effects.AddRange(effects);
            return card;
        }).ToList();
    }
}
