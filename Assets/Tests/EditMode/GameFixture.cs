using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Drives a complete fight the way the UI does (dismiss popups, click players and shields,
// scan cards) and records every message the players would see.
public sealed class GameFixture : IDisposable
{
    private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
    private int _nextCardId;
    private readonly List<CardData> _cards = new List<CardData>();

    public GameSession Game { get; }
    public BossController Boss => Game.Boss;
    public List<string> Messages { get; } = new List<string>();
    public string LastMessage => Messages[Messages.Count - 1];

    public GameFixture(int playerCount = 3, int actionsPerPlayer = 3, int bossHP = 50, int shield = 0,
        int bossDamage = 5, BossTrigger[] triggers = null, CardEffect[][] cards = null, IRandom random = null,
        bool trackHeroes = false, CurseCardData[] curses = null, HeroType hero = HeroType.All, ClassType heroClass = ClassType.All,
        Action<BossData> configure = null, bool onlyNecessaryMessages = false,
        CardCollection collection = null, CardData[] owned = null)
    {
        BossData boss = Create<BossData>();
        boss.bossName = "Test Boss";
        boss.maxHP = bossHP;
        boss.initialShields = new BossShieldSet { melee = shield, ranged = shield, magic = shield };
        boss.attacks.Add(new BossAttack
        {
            name = "Hit",
            minDamage = bossDamage,
            maxDamage = bossDamage,
            statusEffect = StatusEffectType.Poison
        });
        if (triggers != null)
            boss.modularTriggers.AddRange(triggers);
        configure?.Invoke(boss);

        foreach (CardEffect[] effects in cards ?? new CardEffect[0][])
        {
            CardData card = Create<CardData>();
            card.cardName = $"Card {_nextCardId}";
            card.qrId = $"card-{_nextCardId++}";
            card.effects.AddRange(effects);
            _cards.Add(card);
        }

        Game = new GameSession(new GameSetup
        {
            Boss = boss,
            Players = Enumerable.Range(1, playerCount).Select(number => new Player(number, null, hero, heroClass)).ToList(),
            Cards = collection != null ? collection.GetPlayable(owned) : _cards,
            MissingCards = collection != null ? collection.GetMissing(owned) : new List<CardData>(),
            Curses = curses ?? new CurseCardData[0],
            ActionsPerPlayer = actionsPerPlayer,
            TrackHeroes = trackHeroes,
            OnlyNecessaryMessages = onlyNecessaryMessages,
            Random = random ?? new SystemRandom()
        });
        Game.Dialogs.OnMessagePopupRequested += (title, message) => Messages.Add(message);
        Game.Start();
    }

    public CardData Card(int index) => _cards[index];
    public Player Player(int number) => Game.Players[number - 1];

    // Runs phase by phase until the given phase waits for the players.
    public void AdvanceTo(GamePhase phase, int round = 1)
    {
        for (int i = 0; i < 200; i++)
        {
            if (Game.CurrentPhase == phase && Game.Round == round)
                return;

            if (Game.Dialogs.IsStartPlayerSelectionActive)
                Assert.Fail("Reached the Action phase; the test must play it.");
            DismissOpenDialog();
            Game.Tick();
        }
        Assert.Fail($"Phase {phase} in round {round} was not reached; stuck in {Game.CurrentPhase}, round {Game.Round}.");
    }

    public void StartActionPhase(int startPlayer = 1, int round = 1)
    {
        AdvanceTo(GamePhase.Action, round);
        ClickPlayer(startPlayer);
    }

    public void ClickPlayer(int number) => Game.HandlePlayerPanelClicked(Player(number));

    public bool Scan(int cardIndex) => Game.UseCardByQrId(_cards[cardIndex].qrId);

    // Scans a card and acknowledges popups until the game waits for a selection or a new card.
    public void Play(int cardIndex)
    {
        Assert.That(Scan(cardIndex), Is.True, "The card was refused.");
        DismissMessages();
    }

    public void DismissMessages()
    {
        for (int i = 0; i < 100 && Game.Dialogs.HasActiveMessagePopup && !Game.Dialogs.IsChoosing; i++)
            Game.DismissMessagePopup();
        Assert.That(Game.Dialogs.HasActiveMessagePopup && !Game.Dialogs.IsChoosing, Is.False, "Popups never end.");
    }

    // Answers the open question and acknowledges what follows.
    public void Choose(string answer)
    {
        Assert.That(Game.Dialogs.IsChoosing, Is.True, "No question is open.");
        int index = Game.Dialogs.ActiveOptions.ToList().IndexOf(answer);
        Assert.That(index, Is.Not.Negative, $"'{answer}' is not an answer.");
        Game.ChooseOption(index);
        DismissMessages();
    }

    public void ChoosePlayer(int number)
    {
        Assert.That(Game.Dialogs.IsSelectingPlayer, Is.True, "No player selection is active.");
        ClickPlayer(number);
        DismissMessages();
    }

    public void ChooseShield(ShieldType type)
    {
        Assert.That(Game.TrySelectShieldTarget(type), Is.True, "No shield selection is active.");
        DismissMessages();
    }

    // Lets every player use up their actions with the given card.
    public void FinishActionPhase(int cardIndex)
    {
        for (int i = 0; i < 100 && Game.CurrentPhase == GamePhase.Action; i++)
        {
            if (Game.Players.Any(player => player.HasActionsRemaining))
                Play(cardIndex);
            Game.Tick();
        }
        Assert.That(Game.CurrentPhase, Is.EqualTo(GamePhase.Attack));
    }

    public void Tick() => Game.Tick();

    public void Dispose()
    {
        foreach (ScriptableObject asset in _assets)
            UnityEngine.Object.DestroyImmediate(asset);
    }

    private void DismissOpenDialog()
    {
        if (Game.Dialogs.HasActiveMessagePopup)
            Game.DismissMessagePopup();
        else if (Game.Dialogs.HasActivePhasePopup)
            Game.DismissPhasePopup();
    }

    private T Create<T>() where T : ScriptableObject
    {
        T asset = ScriptableObject.CreateInstance<T>();
        _assets.Add(asset);
        return asset;
    }
}
