using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Thinks up a whole campaign: a boss for every stage, each a little stronger, and a chest after every
// fight. The story is left to the players.
public sealed class CampaignInventor
{
    private const int CardsPerChest = 4;

    private readonly SimulationCards _simulation;
    private readonly IReadOnlyList<CardData> _cards;
    private readonly int[] _ranks;
    private readonly List<BossInvention> _bosses = new List<BossInvention>();

    public bool IsComplete => _bosses.Count == _ranks.Length && _bosses[_bosses.Count - 1].IsComplete;
    public float Progress => (_bosses.Count(boss => boss.IsComplete) + (_bosses.Count > 0 && !_bosses[_bosses.Count - 1].IsComplete ? _bosses[_bosses.Count - 1].Progress : 0)) / _ranks.Length;
    public int Stage => Mathf.Max(1, _bosses.Count);

    public CampaignInventor(SimulationCards simulation, IReadOnlyList<CardData> cards, int stages, int lastRank)
    {
        _simulation = simulation;
        _cards = cards;
        _ranks = GetRanks(stages, lastRank);
    }

    // Rises by one with every stage if there is room, otherwise some stages share a rank.
    public static int[] GetRanks(int stages, int lastRank) =>
        Enumerable.Range(0, stages).Select(i => stages == 1 ? lastRank : Mathf.RoundToInt(Mathf.Lerp(Mathf.Max(1, lastRank - stages + 1), lastRank, i / (stages - 1f)))).ToArray();

    public void Run(float seconds)
    {
        if (IsComplete)
            return;
        if (_bosses.Count == 0 || _bosses[_bosses.Count - 1].IsComplete)
            _bosses.Add(new BossInvention(_simulation, _ranks[_bosses.Count]));
        _bosses[_bosses.Count - 1].Run(seconds);
    }

    // The new bosses and cards are also in their own workshops afterwards.
    public CampaignPlan Create(BossStore bosses, CardStore cards)
    {
        var random = new SystemRandom();
        var plan = new CampaignPlan { title = Texts.Get("Zufällige Kampagne"), startRank = _ranks[0] - 1, cover = new StoryPicture { figure = StoryPicture.StageBoss } };
        var used = new HashSet<string>();
        for (int i = 0; i < _bosses.Count; i++)
        {
            CustomBoss boss = bosses.Add(_bosses[i].Boss, _bosses[i].Pictures);
            CampaignStage stage = CampaignStage.Create();
            stage.title = boss.Data.bossName;
            stage.boss = boss.Data.name;
            plan.stages.Add(stage);
            if (i == _bosses.Count - 1)
                break;
            (CardData invented, string template) = CardGenerator.Create(random, _ranks[i], _cards);
            stage.loot.Add(cards.Add(invented, new BossPicture { template = template }).Data.name);
            stage.loot.AddRange(PickLoot(_cards, _ranks[i], CardsPerChest - 1, used, random));
        }
        return plan;
    }

    // From the cards of the game with these stars. If there are not enough left, the next stars help out.
    public static List<string> PickLoot(IReadOnlyList<CardData> cards, int stars, int count, ISet<string> used, IRandom random)
    {
        var picked = new List<string>();
        foreach (int near in Enumerable.Range(1, HeroGroup.MaxRank).OrderBy(other => Mathf.Abs(other - stars)).ThenBy(other => other))
        {
            List<CardData> left = HeroDeck.GetLoot(cards, near).Where(card => !used.Contains(card.name)).ToList();
            while (left.Count > 0 && picked.Count < count)
            {
                CardData card = left[random.Range(0, left.Count)];
                left.Remove(card);
                used.Add(card.name);
                picked.Add(card.name);
            }
        }
        return picked;
    }
}
