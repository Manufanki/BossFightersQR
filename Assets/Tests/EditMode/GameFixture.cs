using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Drives a complete fight the way the UI does (dismiss popups, click players and shields,
// scan cards) and records every message the players would see.
public sealed class GameFixture : IDisposable
{
    private readonly GameObject _gameObject;
    private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
    private int _nextCardId;
    private readonly List<CardData> _cards = new List<CardData>();

    public GameManager Game { get; }
    public BossController Boss => Game.Boss;
    public List<string> Messages { get; } = new List<string>();
    public string LastMessage => Messages[Messages.Count - 1];

    public GameFixture(int playerCount = 3, int actionsPerPlayer = 3, int bossHP = 50, int shield = 0,
        int bossDamage = 5, BossTrigger[] triggers = null, CardEffect[][] cards = null)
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

        foreach (CardEffect[] effects in cards ?? new CardEffect[0][])
        {
            CardData card = Create<CardData>();
            card.cardName = $"Card {_nextCardId}";
            card.qrId = $"card-{_nextCardId++}";
            card.effects.AddRange(effects);
            _cards.Add(card);
        }

        CardDatabase database = Create<CardDatabase>();
        Set(database, "cards", _cards);

        _gameObject = new GameObject("Game under test");
        Game = _gameObject.AddComponent<GameManager>();
        Set(Game, "players", Enumerable.Range(1, playerCount).Select(number => new Player(number)).ToList());
        Set(Game, "actionsPerPlayer", actionsPerPlayer);
        Set(Game, "bossData", boss);
        Set(Game, "cardDatabase", database);
        Set(Game, "qrCodeReader", _gameObject.AddComponent<QRCodeReader>());
        Game.Dialogs.OnMessagePopupRequested += (title, message) => Messages.Add(message);
        Call("Awake");
        Call("Start");
    }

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
            Call("Update");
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
        for (int i = 0; i < 100 && Game.Dialogs.HasActiveMessagePopup; i++)
            Game.DismissMessagePopup();
        Assert.That(Game.Dialogs.HasActiveMessagePopup, Is.False, "Popups never end.");
    }

    public void ChoosePlayer(int number)
    {
        Assert.That(Game.Dialogs.IsSelectingPlayer, Is.True, "No player selection is active.");
        ClickPlayer(number);
        DismissMessages();
    }

    public void ChooseShield(DamageType type)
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
            Call("Update");
        }
        Assert.That(Game.CurrentPhase, Is.EqualTo(GamePhase.Attack));
    }

    public void Tick() => Call("Update");

    public void Dispose()
    {
        UnityEngine.Object.DestroyImmediate(_gameObject);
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

    private void Call(string method) =>
        typeof(GameManager).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Game, null);

    private static void Set(object target, string field, object value) =>
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
}
