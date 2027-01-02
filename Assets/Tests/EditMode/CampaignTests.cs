using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Campaigns of the players: their files, what is missing in them, and the way of a group through them.
public class CampaignTests
{
    private static CardData[] _gameCards;
    private static BossData[] _gameBosses;

    private string _folder;
    private BossStore _bosses;
    private CardStore _cards;
    private CampaignStore _campaigns;

    [OneTimeSetUp]
    public void LoadGame()
    {
        _gameCards = Resources.LoadAll<CardData>("Cards");
        _gameBosses = Resources.LoadAll<BossData>("Bosses").Where(boss => boss.attacks.Count > 0).ToArray();
    }

    [SetUp]
    public void CreateFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), $"CampaignTests-{Guid.NewGuid():N}");
        foreach (string folder in new[] { "Bosses", "Cards", "Campaigns" })
            Directory.CreateDirectory(Path.Combine(_folder, folder));
        _bosses = new BossStore(Path.Combine(_folder, "Bosses"));
        _cards = new CardStore(Path.Combine(_folder, "Cards"));
        _campaigns = new CampaignStore(Path.Combine(_folder, "Campaigns"));
    }

    [TearDown]
    public void RemoveFolder() => Directory.Delete(_folder, true);

    private static BossData FindBoss(string name) => _gameBosses.FirstOrDefault(boss => boss.name == name);
    private static string GetBoss(int rank) => _gameBosses.First(boss => boss.rank == rank).name;
    private static List<string> GetLoot(int stars, int count) => HeroDeck.GetLoot(_gameCards, stars).Take(count).Select(card => card.name).ToList();

    private CampaignContent Open(CampaignPlan plan, string id = "test") => new CampaignContent(id, plan, new CampaignSources
    {
        FindStandardBoss = FindBoss, GameCards = _gameCards, FindBoss = _bosses.FindByName, FindCard = _cards.FindByName,
        BossPictures = new BossPictures(_bosses, FindBoss), CardPictures = new CardPictures(_cards, name => _gameCards.FirstOrDefault(card => card.name == name)),
        StoryPictures = new PictureCache(_campaigns.ReadPicture)
    });

    private CampaignPlan CreatePlan()
    {
        var plan = new CampaignPlan { title = "Der gestohlene Mond" };
        foreach (int rank in new[] { 1, 2, 4 })
        {
            CampaignStage stage = CampaignStage.Create();
            stage.title = $"Etappe mit Rang {rank}";
            stage.boss = GetBoss(rank);
            stage.loot = GetLoot(rank, 4);
            plan.stages.Add(stage);
        }
        return plan;
    }

    private static PartyMember[] CreateHeroes() => new[]
    {
        new PartyMember { hero = HeroType.Dwarf, heroClass = ClassType.Warrior, seat = 0 },
        new PartyMember { hero = HeroType.Elf, heroClass = ClassType.Mage, seat = 3 }
    };

    private CustomCard CreateCard(string name = "Pfanne des Grauens")
    {
        var card = ScriptableObject.CreateInstance<CardData>();
        card.cardName = name;
        card.lootStars = 2;
        card.effects.Add(new ProtectionCardEffect());
        return _cards.Add(card);
    }

    [Test]
    public void CampaignsAreStillThereNextTime()
    {
        CampaignPlan plan = CreatePlan();
        plan.intro.Add(new StoryPage { text = "Der Mond ist weg." });
        CustomCampaign campaign = _campaigns.Add(plan);
        campaign.Plan.intro[0].picture.upload.file = _campaigns.AddPicture(campaign, new byte[] { 1, 2, 3 });
        _campaigns.Save(campaign);

        CustomCampaign loaded = new CampaignStore(Path.Combine(_folder, "Campaigns")).Campaigns.Single();
        Assert.That(JsonUtility.ToJson(loaded.Plan), Is.EqualTo(JsonUtility.ToJson(campaign.Plan)));
        CustomCampaign copy = _campaigns.Copy(campaign);
        Assert.That(copy.Plan.stages.Select(stage => stage.id).Intersect(campaign.Plan.stages.Select(stage => stage.id)), Is.Empty);
        _campaigns.Delete(campaign);
        Assert.That(_campaigns.ReadPicture(copy.Plan.intro[0].picture.upload.file), Is.EqualTo(new byte[] { 1, 2, 3 }));
    }

    [Test]
    public void TheCheckFindsWhatIsMissing()
    {
        CampaignPlan plan = CreatePlan();
        Assert.That(CampaignCheck.IsReady(Open(plan)), Is.True, string.Join(", ", CampaignCheck.Run(Open(plan)).Select(problem => problem.Text)));
        plan.stages[2].loot.Clear();
        Assert.That(CampaignCheck.IsReady(Open(plan)), Is.True, "Nobody needs loot after the end.");

        plan.stages[0].boss = string.Empty;
        plan.stages[1].loot = plan.stages[0].loot.ToList();
        List<CampaignProblem> problems = CampaignCheck.Run(Open(plan)).Where(problem => !problem.IsHint).ToList();
        Assert.That(problems.Count(problem => problem.Stage == 0 && problem.StagePage == StagePage.Boss), Is.EqualTo(1));
        Assert.That(problems.Count(problem => problem.Stage == 1 && problem.StagePage == StagePage.Loot), Is.EqualTo(4), "Every card exists only once.");
    }

    [Test]
    public void DeletedCardsAndBossesAreNoticedAndTheirCampaignsAreNamed()
    {
        CampaignPlan plan = CreatePlan();
        CustomCard card = CreateCard();
        CustomBoss boss = _bosses.Copy(_bosses.Add(UnityEngine.Object.Instantiate(FindBoss(GetBoss(2)))));
        plan.stages[0].loot.Add(card.Data.name);
        plan.stages[1].boss = boss.Data.name;
        CustomCampaign campaign = _campaigns.Add(plan);
        Assert.That(_campaigns.FindUsers(card.Data.name).Single(), Is.EqualTo(campaign));
        Assert.That(_campaigns.FindUsers(boss.Data.name).Single(), Is.EqualTo(campaign));
        Assert.That(CampaignCheck.IsReady(Open(plan)), Is.True);
        _cards.Delete(card);
        _bosses.Delete(boss);
        Assert.That(CampaignCheck.Run(Open(plan)).Count(problem => !problem.IsHint), Is.EqualTo(2));
    }

    [Test]
    public void TheGroupRisesAndFindsLootOnlyInThisCampaign()
    {
        CampaignPlan plan = CreatePlan();
        CustomCard own = CreateCard();
        plan.stages[0].loot[0] = own.Data.name;
        CampaignContent content = Open(plan);
        PartyMember[] heroes = CreateHeroes();
        heroes[0].loot.Add(GetLoot(5, 1)[0]);
        CampaignProgress saved = null;
        var run = new CampaignRun(content, CampaignRun.CreateProgress(content, "group"), heroes, progress => saved = progress);
        Assert.That((run.Rank, run.Current, run.IsOpen(1)), Is.EqualTo((0, 0, false)));
        Assert.That(run.Party.Members.SelectMany(member => member.loot), Is.Empty, "Loot from outside stays outside.");
        Assert.That(run.Cards.Where(card => card.lootStars > 0), Is.Empty);

        VictoryLoot loot = run.RecordVictory(0, Difficulty.Advanced, true);
        Assert.That((run.Rank, run.Current, run.IsOpen(1), run.IsOpen(2)), Is.EqualTo((1, 1, true, false)));
        Assert.That(loot.Cards.Select(card => card.name), Is.EquivalentTo(plan.stages[0].loot));
        Assert.That(loot.Choose(loot.Members[0], own.Data), Is.True);
        Assert.That(saved.heroes.Find(hero => hero.hero == HeroType.Dwarf).loot, Is.EqualTo(new[] { own.Data.name }));
        Assert.That(HeroDeck.Build(run.Party.Members[0], run.Cards, HeroGroup.MaxRank), Has.Member(own.Data));
        Assert.That(HeroDeck.Build(run.Party.Members[1], run.Cards, HeroGroup.MaxRank), Has.No.Member(own.Data));
        Assert.That(heroes[0].loot, Has.Count.EqualTo(1), "The deck of the group is another one.");

        // Winning again brings neither rank nor cards.
        Assert.That(run.RecordVictory(0, Difficulty.Advanced, true).IsEmpty, Is.True);

        // The next evening one of them is missing.
        var later = new CampaignRun(content, JsonUtility.FromJson<CampaignProgress>(JsonUtility.ToJson(saved)), new[] { heroes[1] }, null);
        Assert.That((later.Current, later.Rank), Is.EqualTo((1, 1)));
        later.Seat(heroes);
        Assert.That(later.Party.Members.Single(member => member.hero == HeroType.Dwarf).loot, Is.EqualTo(new[] { own.Data.name }));
    }

    [Test]
    public void EveryHeroTakesAsManyCardsAsTheCampaignAllows([Values(1, 2)] int count)
    {
        CampaignPlan plan = CreatePlan();
        plan.cardsPerHero = count;
        plan.stages[0].loot = GetLoot(1, 2).Concat(GetLoot(2, 2)).ToList();
        plan.stages[1].loot = GetLoot(3, 4);
        CampaignContent content = Open(plan);
        var run = new CampaignRun(content, CampaignRun.CreateProgress(content, "group"), CreateHeroes(), null);
        VictoryLoot loot = run.RecordVictory(0, Difficulty.Advanced, true);
        PartyMember dwarf = loot.Members[0];
        foreach (CardData card in loot.Cards)
            loot.Choose(dwarf, card);
        Assert.That(loot.CountChosen(dwarf), Is.EqualTo(count));
    }

    [Test]
    public void ATrialStartsInTheMiddleWithTheLootSoFar()
    {
        CampaignPlan plan = CreatePlan();
        CampaignRun run = CampaignRun.CreateTrial(Open(plan), new CampaignPlace(), CreateHeroes(), 2);
        Assert.That((run.Current, run.Rank, run.IsTrial), Is.EqualTo((2, 2, true)));
        foreach (PartyMember member in run.Party.Members)
            Assert.That(member.loot, Has.Count.EqualTo(2));
        Assert.That(run.Party.Members.SelectMany(member => member.loot).Distinct().Count(), Is.EqualTo(4));
    }

    [Test]
    public void EveryGroupHasItsOwnProgress()
    {
        const string key = "CampaignTests";
        PlayerPrefs.DeleteKey(key);
        try
        {
            CampaignContent content = Open(CreatePlan());
            var store = new CampaignProgressStore(key);
            new CampaignRun(content, CampaignRun.CreateProgress(content, "a"), CreateHeroes(), store.Save).RecordVictory(0, Difficulty.Advanced, false);
            new CampaignRun(content, CampaignRun.CreateProgress(content, "b"), CreateHeroes(), store.Save).SawIntro();
            var loaded = new CampaignProgressStore(key);
            Assert.That((loaded.Find("a", "test").rank, loaded.Find("b", "test").rank), Is.EqualTo((1, 0)));
            Assert.That(loaded.GetAll("a").Single().title, Is.EqualTo("Der gestohlene Mond"));
            loaded.Forget("test");
            Assert.That(new CampaignProgressStore(key).GetAll("a"), Is.Empty);
        }
        finally
        {
            PlayerPrefs.DeleteKey(key);
        }
    }

    [Test]
    public void TheRanksOfARandomCampaignRise()
    {
        Assert.That(CampaignInventor.GetRanks(4, 4), Is.EqualTo(new[] { 1, 2, 3, 4 }));
        Assert.That(CampaignInventor.GetRanks(3, 10), Is.EqualTo(new[] { 8, 9, 10 }));
        Assert.That(CampaignInventor.GetRanks(1, 6), Is.EqualTo(new[] { 6 }));
        int[] crowded = CampaignInventor.GetRanks(8, 3);
        Assert.That(crowded, Is.Ordered);
        Assert.That((crowded[0], crowded[7]), Is.EqualTo((1, 3)));
    }

    [Test]
    public void TheChestOfARandomCampaignHasNoCardTwice()
    {
        var used = new HashSet<string>();
        var random = new SystemRandom(3);
        List<string> all = Enumerable.Range(0, 8).SelectMany(_ => CampaignInventor.PickLoot(_gameCards, 2, 3, used, random)).ToList();
        Assert.That(all, Has.Count.EqualTo(24).And.Unique);
    }

    [Test]
    public void ACampaignBringsItsBossesAndCardsToTheServer()
    {
        CampaignPlan plan = CreatePlan();
        CustomCard card = CreateCard();
        CustomBoss boss = _bosses.Add(UnityEngine.Object.Instantiate(FindBoss(GetBoss(2))), new[] { new BossPicture { template = GetBoss(2) } });
        plan.stages[0].loot.Add(card.Data.name);
        plan.stages[1].boss = boss.Data.name;
        CampaignBundle bundle = CampaignBundle.Read(CampaignBundle.Write(Open(plan), new Dictionary<string, string>()));
        Assert.That(bundle.bosses.Single().id, Is.EqualTo(boss.Id));
        Assert.That(bundle.cards.Single().id, Is.EqualTo(card.Id));
        Assert.That(JsonUtility.ToJson(bundle.plan), Is.EqualTo(JsonUtility.ToJson(plan)));
        Assert.That(CampaignCover.Describe(Open(plan)).Template.Length, Is.LessThanOrEqualTo(60));
    }

    [Test]
    public void TheChanceCountsTheLootOfEarlierChests()
    {
        var simulation = new SimulationCards(_gameCards, Resources.LoadAll<HeroCardData>("HeroCards"), AssetDatabase.LoadAssetAtPath<ReferenceCardDatabase>("Assets/Resources/ReferenceCards/_ReferenceCardDatabase.asset").Curses, ScriptableObject.CreateInstance<CardData>());
        CampaignPlan plan = CreatePlan();
        float Measure()
        {
            var analysis = new StageAnalysis(simulation, Open(plan), 1);
            while (!analysis.IsComplete)
                analysis.Run(1);
            return analysis.WinRate;
        }
        float usual = Measure();
        // A card that nobody else knows, far too strong for its stars.
        CustomCard own = CreateCard();
        ((ProtectionCardEffect)own.Data.effects[0]).protection.constant = 50;
        own.Data.effects.Add(new AttackCardEffect { damage = new EffectValue { constant = 30 } });
        _cards.Save(own);
        CustomCard second = _cards.Copy(own);
        plan.stages[0].loot = new List<string> { own.Data.name, second.Data.name };
        Assert.That(Measure(), Is.GreaterThan(usual));
    }

    [Test]
    public void EveryStandardCampaignIsATemplate()
    {
        foreach (CampaignData campaign in Resources.LoadAll<CampaignData>("Campaigns").Where(campaign => campaign.bosses.Count > 0))
        {
            CampaignPlan plan = MyCampaignsScreen.CreateFrom(campaign, _gameCards);
            Assert.That(CampaignCheck.Run(Open(plan)).Where(problem => !problem.IsHint).Select(problem => problem.Text), Is.Empty, campaign.title);
        }
    }

    [Test]
    public void FourCardsShareASheet()
    {
        var picture = new CardPdf.Picture { Jpeg = new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 }, Width = 1, Height = 1 };
        int CountPages(int cards)
        {
            string pdf = Encoding.ASCII.GetString(CardPdf.WriteSheets(Enumerable.Repeat(picture, cards).ToList(), Enumerable.Range(0, cards).Select(i => $"code{i}").ToList(), picture));
            return pdf.Split(new[] { "/Type /Page " }, StringSplitOptions.None).Length - 1;
        }
        Assert.That(new[] { 1, 4, 5 }.Select(CountPages), Is.EqualTo(new[] { 1, 1, 2 }));
    }

    private List<string> GetItems(CampaignRun run) => run.Items.Select(item => item.name).ToList();

    private CustomCard CreateItem(string name)
    {
        CardData item = MyCardsScreen.CreateEmptyItem();
        item.cardName = name;
        return _cards.Add(item);
    }

    [Test]
    public void WithoutAChoiceItemsComeWithTheRankAndOwnOnesFromTheChest()
    {
        CampaignPlan plan = CreatePlan();
        CustomCard start = CreateItem("Kompass"), found = CreateItem("Laterne");
        plan.startItems.Add(start.Data.name);
        plan.stages[0].loot.Add(found.Data.name);
        CampaignContent content = Open(plan);
        Assert.That(CampaignCheck.IsReady(content), Is.True);
        Assert.That(content.GetOwnCards(), Is.EquivalentTo(new[] { start, found }), "Both belong to the campaign.");
        var run = new CampaignRun(content, CampaignRun.CreateProgress(content, "group"), CreateHeroes(), null);
        Assert.That(GetItems(run), Is.EquivalentTo(new[] { "Heiltrank", "Rucksack", start.Data.name }));
        VictoryLoot loot = run.RecordVictory(0, Difficulty.Advanced, true);
        Assert.That(loot.Items.Select(item => item.name), Is.EquivalentTo(new[] { "Glücksbringer", found.Data.name }));
        Assert.That(GetItems(run), Is.EquivalentTo(new[] { "Heiltrank", "Rucksack", "Glücksbringer", start.Data.name, found.Data.name }));
    }

    [Test]
    public void ACampaignCanDecideWhenTheHeroesGetWhichItem()
    {
        CampaignPlan plan = CreatePlan();
        plan.choosesItems = true;
        plan.startItems.Add("Trinkschlauch");
        plan.stages[1].loot.Add("Rucksack");
        CampaignContent content = Open(plan);
        var run = new CampaignRun(content, CampaignRun.CreateProgress(content, "group"), CreateHeroes(), null);
        Assert.That(GetItems(run), Is.EqualTo(new[] { "Trinkschlauch" }));
        Assert.That(run.RecordVictory(0, Difficulty.Advanced, true).Items, Is.Empty, "The rank brings nothing.");
        Assert.That(run.RecordVictory(1, Difficulty.Advanced, true).Items.Select(item => item.name), Is.EqualTo(new[] { "Rucksack" }));
        Assert.That(GetItems(run), Is.EquivalentTo(new[] { "Trinkschlauch", "Rucksack" }));
        Assert.That(GetItems(CampaignRun.CreateTrial(content, new CampaignPlace(), CreateHeroes(), 2)), Is.EquivalentTo(new[] { "Trinkschlauch", "Rucksack" }));
    }

    [Test]
    public void AMissingStartItemIsNoticedAndACopyBringsItAlong()
    {
        CampaignPlan plan = CreatePlan();
        CustomCard item = CreateItem("Kompass");
        plan.startItems.Add(item.Data.name);
        CustomCampaign campaign = _campaigns.Add(plan);
        Assert.That(_campaigns.FindUsers(item.Data.name), Is.EqualTo(new[] { campaign }));
        CustomCampaign copy = _campaigns.Import(Open(plan), _bosses, _cards);
        Assert.That(copy.Plan.startItems.Single(), Is.Not.EqualTo(item.Data.name));
        Assert.That(_cards.FindByName(copy.Plan.startItems.Single()).Data.cardName, Is.EqualTo("Kompass"));
        _cards.Delete(item);
        Assert.That(CampaignCheck.Run(Open(plan)).Single(problem => !problem.IsHint).Page, Is.EqualTo(CampaignPage.Items));
    }
}
