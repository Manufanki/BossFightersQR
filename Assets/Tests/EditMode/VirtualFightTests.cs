using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Random fights with the real cards and bosses. The simulator (Tools/BattleSimulator) plays more of them.
public class VirtualFightTests
{
    [Test]
    public void NoCardIsLostAndNoFightGetsStuck([NUnit.Framework.Range(0, 10)] int rank)
    {
        CardData[] cards = Resources.LoadAll<CardData>("Cards");
        var heroCards = new HeroCardRegistry(Resources.LoadAll<HeroCardData>("HeroCards"));
        CurseCardData[] curses = Resources.LoadAll<CurseCardData>("ReferenceCards");
        foreach (BossData boss in Resources.LoadAll<BossData>("Bosses").Where(boss => boss.attacks.Count > 0))
        {
            PartyMember[] party = Enumerable.Range(0, 2 + rank % 3).Select(i => new PartyMember
            {
                hero = (HeroType)(1 + (rank + i) % 4), heroClass = (ClassType)(1 + (rank * 3 + i) % 4)
            }).ToArray();
            var bot = new VirtualFightBot(boss, party, cards, heroCards, curses, rank, rank * 100 + boss.rank, rank % 2 == 0);
            bot.Play();
            Assert.That(bot.Problems, Is.Empty, boss.bossName);
        }
    }

    [Test]
    public void EveryCardHasItsPicture()
    {
        CardData[] cards = Resources.LoadAll<CardData>("Cards");
        Assert.That(cards.Where(card => card.picture == null).Select(card => card.cardName), Is.Empty);
        Assert.That(cards.Select(card => card.picture).Distinct().Count(), Is.EqualTo(cards.Length));
    }
}
