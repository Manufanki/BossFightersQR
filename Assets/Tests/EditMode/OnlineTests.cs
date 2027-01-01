using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Lobbies, and fights that several devices play together.
public class OnlineTests
{
    private FakeLobbyServer _server;
    private readonly List<OnlineLobby> _lobbies = new List<OnlineLobby>();
    private float _time;

    [SetUp]
    public void Begin()
    {
        _server = new FakeLobbyServer();
        _lobbies.Clear();
        _time = 0;
    }

    private static PartyMember Hero(int seat, string name, HeroType hero, ClassType heroClass) =>
        new PartyMember { seat = seat, name = name, hero = hero, heroClass = heroClass };

    private OnlineLobby Found(params PartyMember[] members) => Add(OnlineLobby.Found(_server.Connect("founder"),
        new HeroGroup { id = "group", name = "Runde", rank = 2, members = members.ToList() }));

    private OnlineLobby Join(string member, string code) => Add(OnlineLobby.Join(_server.Connect(member), code));

    private OnlineLobby Add(OnlineLobby lobby)
    {
        _lobbies.Add(lobby);
        Wait();
        return lobby;
    }

    // Long enough for every device to hear of everything.
    private void Wait()
    {
        for (int i = 0; i < 50; i++)
        {
            _time += 0.5f;
            foreach (OnlineLobby lobby in _lobbies)
                lobby.Update(_time);
            _server.Step();
        }
    }

    private void Send(OnlineLobby lobby, string kind, object data)
    {
        lobby.Send(kind, data);
        Wait();
    }

    [Test]
    public void PlayersJoinWithTheCodeAndTakeTheirHeroes()
    {
        OnlineLobby founder = Found(Hero(1, "Anna", HeroType.Elf, ClassType.Mage), Hero(4, "Ben", HeroType.Troll, ClassType.Warrior));
        OnlineLobby guest = Join("guest", $" {founder.Code.ToLowerInvariant()} ");
        Assert.That(guest.State.Group.name, Is.EqualTo("Runde"));
        Assert.That(guest.State.Group.rank, Is.EqualTo(2));
        Assert.That(guest.State.Group.members.Select(member => member.name), Is.EqualTo(new[] { "Anna", "Ben" }));

        Send(guest, LobbyEntryKind.Claim, new LobbySeat { seat = 4 });
        Assert.That(guest.IsMine(4), Is.True);
        Assert.That(founder.IsMine(4), Is.False);

        // Nobody changes or removes the hero of somebody else.
        PartyMember ben = founder.State.Group.members[1].Copy();
        ben.usesPrintedCards = true;
        Send(founder, LobbyEntryKind.Hero, ben);
        Send(founder, LobbyEntryKind.Remove, new LobbySeat { seat = 4 });
        Assert.That(guest.State.Group.members[1].usesPrintedCards, Is.False);
        Send(guest, LobbyEntryKind.Hero, ben);
        Assert.That(founder.State.Group.members[1].usesPrintedCards, Is.True);
    }

    [Test]
    public void EveryLootCardExistsOnce()
    {
        OnlineLobby founder = Found();
        OnlineLobby guest = Join("guest", founder.Code);
        PartyMember anna = Hero(1, "Anna", HeroType.Elf, ClassType.Mage), ben = Hero(4, "Ben", HeroType.Troll, ClassType.Warrior);
        anna.loot.Add("Kettenblitz");
        ben.loot.Add("Kettenblitz");
        founder.Send(LobbyEntryKind.Hero, anna);
        guest.Send(LobbyEntryKind.Hero, ben);
        Wait();
        foreach (OnlineLobby lobby in _lobbies)
            Assert.That(lobby.State.Group.members.Select(member => member.loot.Count), Is.EqualTo(new[] { 1, 0 }));
    }

    // The group had rank 2, so the chest of a boss with rank 3 has one star.
    [Test]
    public void EverybodyChoosesLootForTheirOwnHeroes()
    {
        PartyMember carl = Hero(5, "Carl", HeroType.Dwarf, ClassType.Rogue);
        carl.usesPrintedCards = true;
        OnlineLobby founder = Found(Hero(1, "Anna", HeroType.Elf, ClassType.Mage), Hero(4, "Ben", HeroType.Troll, ClassType.Warrior), carl);
        OnlineLobby guest = Join("guest", founder.Code);
        Send(guest, LobbyEntryKind.Claim, new LobbySeat { seat = 4 });
        Send(founder, LobbyEntryKind.Start, new LobbyFightStart { boss = "Boss", bossRank = 3 });

        CardData Loot(string name)
        {
            var card = ScriptableObject.CreateInstance<CardData>();
            card.name = card.cardName = name;
            card.lootStars = 3;
            return card;
        }
        CardData[] cards = { Loot("A"), Loot("B") };
        VictoryLoot Open(OnlineLobby lobby)
        {
            VictoryLoot loot = OnlineLoot.Create(cards, lobby, lobby.State.Fight);
            lobby.Send(LobbyEntryKind.Finish, new LobbyFightEnd { fight = lobby.State.Fight.Id, isVictory = true });
            return loot;
        }
        VictoryLoot annas = Open(founder), bens = Open(guest);
        Assert.That(annas.Members.Select(member => member.name), Is.EqualTo(new[] { "Anna" }), "Carl takes printed cards from the box.");
        Assert.That(bens.Members.Select(member => member.name), Is.EqualTo(new[] { "Ben" }));

        // Both want the same card at once.
        Assert.That(annas.Choose(annas.Members[0], cards[0]), Is.True);
        Assert.That(bens.Choose(bens.Members[0], cards[0]), Is.True);
        Wait();
        annas.Update();
        bens.Update();
        Assert.That(annas.CountChosen(annas.Members[0]), Is.EqualTo(1));
        Assert.That(bens.CountChosen(bens.Members[0]), Is.EqualTo(0), "Anna was faster.");
        Assert.That(bens.Choose(bens.Members[0], cards[0]), Is.False);
        Assert.That(bens.Choose(bens.Members[0], cards[1]), Is.True);
        Wait();
        foreach (OnlineLobby lobby in _lobbies)
        {
            Assert.That(lobby.State.Group.rank, Is.EqualTo(3));
            Assert.That(lobby.State.Group.members.SelectMany(member => member.loot), Is.EqualTo(new[] { "A", "B" }));
        }
    }

    [Test]
    public void AnUnknownCodeIsReported()
    {
        OnlineLobby lobby = Join("guest", "NOPE");
        Assert.That(lobby.IsOpen, Is.False);
        Assert.That(lobby.Error, Is.EqualTo(LobbyErrors.UnknownCode));
    }

    [Test]
    public void NothingGetsLostWithoutConnection()
    {
        OnlineLobby founder = Found(Hero(1, "Anna", HeroType.Elf, ClassType.Mage));
        _server.IsDown = true;
        Send(founder, LobbyEntryKind.Claim, new LobbySeat { seat = 1 });
        Assert.That(founder.Error, Is.EqualTo(LobbyErrors.NoConnection));
        Assert.That(founder.IsMine(1), Is.False);
        _server.IsDown = false;
        Wait();
        Assert.That(founder.Error, Is.Empty);
        Assert.That(founder.IsMine(1), Is.True);
    }

    [Test]
    public void OnlyTheFirstOfTwoSimultaneousMovesCounts()
    {
        OnlineLobby founder = Found(Hero(1, "Anna", HeroType.Elf, ClassType.Mage));
        OnlineLobby guest = Join("guest", founder.Code);
        Send(founder, LobbyEntryKind.Start, new LobbyFightStart { boss = "Boss", bossRank = 3 });
        Assert.That(founder.IsMine(1), Is.True, "Free heroes belong to whoever starts the fight.");

        founder.Send(LobbyEntryKind.Move, FightMove.Of(FightAction.DismissPhase));
        guest.Send(LobbyEntryKind.Move, FightMove.Of(FightAction.DismissPhase));
        Wait();
        foreach (OnlineLobby lobby in _lobbies)
            Assert.That(lobby.State.Fight.Moves.Count, Is.EqualTo(1));

        LobbyFight fight = founder.State.Fight;
        founder.Send(LobbyEntryKind.Finish, new LobbyFightEnd { fight = fight.Id, isVictory = true });
        guest.Send(LobbyEntryKind.Finish, new LobbyFightEnd { fight = fight.Id, isVictory = true });
        Wait();
        Assert.That(guest.State.Fight, Is.Null);
        Assert.That(guest.State.Group.rank, Is.EqualTo(3));
        Assert.That(guest.State.Group.victories.Single().boss, Is.EqualTo("Boss"));
    }

    [Test]
    public void TheLinkContainsTheCode()
    {
        string link = LobbyLink.Create("https://example.org/Build/?lobby=OLD#top", "AB2C3D");
        Assert.That(link, Is.EqualTo("https://example.org/Build/?lobby=AB2C3D"));
        Assert.That(LobbyLink.ReadCode(link), Is.EqualTo("AB2C3D"));
        Assert.That(LobbyLink.ReadCode("https://example.org/Build/"), Is.Empty);
    }

    // Random taps on every device, with late and lost answers and reloaded pages.
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void AllDevicesShowTheSameFight(int seed)
    {
        List<T> Load<T>(string folder) where T : ScriptableObject => AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal).Select(AssetDatabase.LoadAssetAtPath<T>).ToList();
        BossData boss = Load<BossData>("Assets/Resources/Bosses").Where(entry => entry.attacks.Count > 0 && entry.rank > 0).ElementAt(seed);
        var party = new List<PartyMember>
        {
            Hero(0, "Anna", HeroType.Elf, ClassType.Mage), Hero(1, "Ben", HeroType.Troll, ClassType.Warrior), Hero(2, "Cleo", HeroType.Dwarf, ClassType.Druid)
        };
        var bot = new OnlineFightBot(boss, party, Load<CardData>("Assets/Resources/Cards"), new HeroCardRegistry(Load<HeroCardData>("Assets/Resources/HeroCards")),
            Load<CurseCardData>("Assets/Resources/ReferenceCards"), 2, seed);
        bot.Play();
        Assert.That(bot.Problems, Is.Empty);
    }
}
