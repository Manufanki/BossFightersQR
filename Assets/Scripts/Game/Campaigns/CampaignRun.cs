using System;
using System.Collections.Generic;
using System.Linq;

// A campaign while a group plays it: what is open, which cards were found and what the heroes carry.
public sealed class CampaignRun
{
    private readonly Action<CampaignProgress> _save;

    public CampaignContent Content { get; }
    public CampaignProgress Progress { get; }
    // The heroes of the group with their decks of this campaign.
    public Party Party { get; } = new Party();
    // Only to look at it from the editor. Nothing is saved, and the editor opens again afterwards.
    public CampaignPlace Place { get; private set; }
    public bool IsTrial => Place != null;

    public CampaignPlan Plan => Content.Plan;
    public int Rank => Progress.rank;

    // The first stage that is not won yet, or the number of stages.
    public int Current => Plan.stages.FindIndex(stage => !Progress.HasBeaten(stage)) is int index && index >= 0 ? index : Plan.stages.Count;
    public bool IsComplete => Current == Plan.stages.Count;
    public bool IsOpen(int stage) => stage <= Current || Progress.HasBeaten(Plan.stages[stage]);

    public CampaignRun(CampaignContent content, CampaignProgress progress, IEnumerable<PartyMember> members, Action<CampaignProgress> save)
    {
        Content = content;
        Progress = progress;
        _save = save;
        // The campaign may have been changed so that the heroes start stronger.
        progress.rank = Math.Max(progress.rank, content.Plan.startRank);
        Seat(members);
    }

    public static CampaignProgress CreateProgress(CampaignContent content, string group) => new CampaignProgress
    {
        campaign = content.Id, group = group, rank = content.Plan.startRank, isOnline = content.IsOnline
    };

    // As if the heroes had won everything before this stage.
    public static CampaignRun CreateTrial(CampaignContent content, CampaignPlace place, IReadOnlyList<PartyMember> members, int stage)
    {
        CampaignProgress progress = CreateProgress(content, string.Empty);
        progress.sawIntro = stage > 0;
        var run = new CampaignRun(content, progress, members.Select(WithoutLoot), null) { Place = place };
        for (int i = 0; i < stage; i++)
        {
            progress.RecordVictory(content.Plan.stages[i], content.FindBoss(content.Plan.stages[i])?.rank ?? 0, Difficulty.Advanced);
            var loot = new VictoryLoot(content.GetLoot(content.Plan.stages[i]), run.Cards, new List<CardData>(), content.Plan.cardsPerHero, run.Party.Members, null);
            foreach (PartyMember member in run.Party.Members)
                foreach (CardData card in loot.Cards.Where(card => HeroDeck.FindOwner(card, member, run.Party.Members) == null).Take(content.Plan.cardsPerHero).ToList())
                    loot.Choose(member, card);
        }
        run.SaveDecks();
        return run;
    }

    private static PartyMember WithoutLoot(PartyMember member)
    {
        PartyMember copy = member.Copy();
        copy.loot.Clear();
        return copy;
    }

    // The same progress with the campaign as it is now, for example after a fight.
    public CampaignRun With(CampaignContent content, IEnumerable<PartyMember> members, Action<CampaignProgress> save) =>
        new CampaignRun(content, Progress, IsTrial ? Party.Members : members, IsTrial ? null : save) { Place = Place };

    // Everybody brings the deck they have in this campaign. New heroes start with their usual action cards.
    public void Seat(IEnumerable<PartyMember> members)
    {
        var taken = new HashSet<string>();
        var heroes = new List<PartyMember>();
        foreach (PartyMember member in members)
        {
            PartyMember hero = member.Copy();
            CampaignHero known = FindHero(member);
            hero.loot = known != null ? known.loot.ToList() : new List<string>();
            if (known != null)
                hero.leftOutCards = known.leftOutCards.ToList();
            // While somebody was away, another hero may have taken their card. There is only one of it.
            hero.loot.RemoveAll(card => !taken.Add(card));
            heroes.Add(hero);
        }
        Party.Load(heroes);
    }

    private CampaignHero FindHero(PartyMember member) => Progress.heroes.Find(hero => hero.hero == member.hero && hero.heroClass == member.heroClass);

    // What the heroes found in the chests so far.
    public List<CardData> Found => Plan.stages.Where(Progress.HasBeaten).SelectMany(Content.GetLoot).Distinct().ToList();

    // The cards the decks are made of: no loot except what was found.
    public IReadOnlyList<CardData> Cards => Content.GameCards.Where(card => card != null && card.lootStars == 0).Union(Found).ToList();

    // Every card that can be shown to the camera.
    public IReadOnlyList<CardData> AllCards => Content.GameCards.Where(card => card != null).Union(Content.GetOwnCards().Select(card => Content.FindCard(card.Data.name))).ToList();

    public IReadOnlyList<CardData> Items => Found.Where(card => card.isItem).ToList();

    // Brings the rank, opens the next stage and hands over the chest. Winning again brings nothing new.
    public VictoryLoot RecordVictory(int index, Difficulty difficulty, bool canChoose)
    {
        CampaignStage stage = Plan.stages[index];
        int oldRank = Rank;
        List<CardData> before = Found;
        Progress.RecordVictory(stage, Content.FindBoss(stage)?.rank ?? 0, difficulty);
        List<CardData> chest = Content.GetLoot(stage).Except(before).ToList();
        List<CardData> items = Content.GameCards.Where(card => card != null && card.isItem && card.fromRank > oldRank && card.fromRank <= Rank)
            .Union(chest.Where(card => card.isItem)).OrderBy(card => card.fromRank).ToList();
        SaveDecks();
        return new VictoryLoot(chest.Where(card => !card.isItem).ToList(), Cards, items, Plan.cardsPerHero, canChoose ? Party.Members : null, _ => SaveDecks());
    }

    public void SawIntro()
    {
        Progress.sawIntro = true;
        Save();
    }

    public void SaveDecks()
    {
        foreach (PartyMember member in Party.Members)
        {
            CampaignHero hero = FindHero(member);
            if (hero == null)
                Progress.heroes.Add(hero = new CampaignHero { hero = member.hero, heroClass = member.heroClass });
            hero.loot = member.loot.ToList();
            hero.leftOutCards = member.leftOutCards.ToList();
        }
        Save();
    }

    private void Save()
    {
        Progress.title = Plan.title;
        Progress.stages = Plan.stages.Count;
        Progress.stage = Current;
        if (Content.IsOnline)
        {
            Progress.banner = Content.Banner;
            Progress.picture = Content.Banner.Length > 0 ? string.Empty : CampaignCover.Describe(Content).Template;
        }
        _save?.Invoke(Progress);
    }
}
