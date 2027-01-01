using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// Plays the real battle scene through its HUD: Inspector references, UI names and the
// connection between buttons and rules.
public class BattleSceneTests
{
    private GameSession _session;
    private VisualElement _root;

    // The scene uses the real settings of this computer, so they are restored after each test.
    private bool _savedTracking;
    private int _savedHealth;
    private bool _savedPicture;
    private bool _savedMessages;
    private bool _savedVirtualCards;

    [UnitySetUp]
    public IEnumerator LoadScene()
    {
        var settings = new GameSettings();
        _savedTracking = settings.TrackHeroes;
        _savedHealth = settings.GetStartHealth(1);
        _savedPicture = settings.ShowCameraPicture;
        _savedMessages = settings.OnlyNecessaryMessages;
        _savedVirtualCards = settings.VirtualCards;
        settings.ShowCameraPicture = true;
        settings.OnlyNecessaryMessages = false;
        settings.VirtualCards = false;
        settings.TrackHeroes = false;
        settings.SetStartHealth(1, Player.DefaultMaxHealth);

        // Nobody knows the hero, so they may play every card.
        var hero = new PartyMember { hero = HeroType.Elf, heroClass = ClassType.Mage };
        var party = new Party();
        party.Load(new[] { hero });
        (hero.hero, hero.heroClass) = (HeroType.All, ClassType.All);
        FightRequest.Current = new FightRequest { Party = party, Boss = CreateBoss(), Difficulty = Difficulty.Advanced };
        SceneManager.sceneLoaded += KeepCameraOff;
        yield return SceneManager.LoadSceneAsync("BattleSimulation");
        SceneManager.sceneLoaded -= KeepCameraOff;
        _session = Object.FindAnyObjectByType<GameManager>().Session;
        _root = null;
        Object.FindAnyObjectByType<PanelRenderer>().RegisterUIReloadCallback((renderer, root, version) => _root = root);
        for (int i = 0; i < 30 && _root == null; i++)
            yield return null;
        Assert.That(_root, Is.Not.Null, "The HUD was not loaded.");
    }

    [TearDown]
    public void RestoreSettings()
    {
        var settings = new GameSettings();
        settings.TrackHeroes = _savedTracking;
        settings.SetStartHealth(1, _savedHealth);
        settings.ShowCameraPicture = _savedPicture;
        settings.OnlyNecessaryMessages = _savedMessages;
        settings.VirtualCards = _savedVirtualCards;
        Object.Destroy(FightRequest.Current?.Boss);
        FightRequest.Current = null;
    }

    // A plain boss without surprises, so the tests do not depend on the bosses of the game.
    private static BossData CreateBoss()
    {
        var boss = ScriptableObject.CreateInstance<BossData>();
        boss.bossName = "Testboss";
        boss.maxHP = 50;
        boss.enrageRound = 5;
        boss.initialShields = new BossShieldSet { melee = 3, ranged = 3, magic = 3 };
        boss.attacks.Add(new BossAttack { name = "Prankenhieb", minDamage = 2, maxDamage = 5, statusEffect = StatusEffectType.Poison });
        boss.modularTriggers.Add(new BossHitReactionTrigger
        {
            hitThreshold = 3, triggerName = "Gegenschlag", popupText = "Ein harter Treffer!",
            effects = { new BossDamagePlayersEffect { damage = new BossEffectValue { constant = 3 } } }
        });
        return boss;
    }

    // Runs before Start, so the tests never switch on the webcam.
    private static void KeepCameraOff(Scene scene, LoadSceneMode mode) =>
        Object.FindAnyObjectByType<QRCodeReader>().enabled = false;

    [UnityTest]
    public IEnumerator AFightCanBePlayedToVictoryThroughTheHud()
    {
        Assert.That(_root.Q<Label>("boss-name").text, Is.EqualTo(_session.Boss.BossName));
        Assert.That(_root.Q<Label>("hp-label").text, Is.EqualTo("50"));
        CardData attack = Resources.LoadAll<CardData>("Cards").First(card =>
            card.effects.Count == 1 && card.effects[0] is AttackCardEffect a && a.damageType == DamageType.Melee);

        for (int i = 0; i < 2000 && !_session.IsGameOver; i++)
        {
            string state = $"Round {_session.Round}, {_session.CurrentPhase}";
            Assert.That(new[] { "turn-banner", "phase-popup" }.Count(IsVisible), Is.LessThan(2), $"{state}: two banners overlap.");
            Assert.That(new[] { "turn-banner", "message-popup" }.Count(IsVisible), Is.LessThan(2), $"{state}: two banners overlap.");
            if (_session.CurrentPhase != GamePhase.Action)
                Assert.That(_root.Q(className: "hero--active"), Is.Null, $"{state}: a hero still looks active.");

            if (IsVisible("message-popup"))
                Click(_root.Q<Button>("close-message-popup-button"));
            else if (_session.Dialogs.IsSelectingPlayer)
                Click(_root.Q("player-row")[0]);
            else if (IsVisible("phase-popup"))
                Click(_root.Q<Button>("close-phase-popup-button"));
            else if (_session.CanScanCard)
                Assert.That(_session.UseCardByQrId(attack.qrId), Is.True);
            yield return null;
        }

        Assert.That(_session.Outcome, Is.EqualTo(GameOutcome.Victory));
        // The number changes when the last blow lands.
        yield return new WaitForSecondsRealtime(1);
        Assert.That(_root.Q<Label>("hp-label").text, Is.EqualTo("0"));
        Assert.That(_root.Q("message-popup").resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden), "The boss falls first.");
        yield return new WaitForSecondsRealtime(2);
        Assert.That(_root.Q("boss-figures").ClassListContains("boss-figures--gone"), Is.True);
        yield return new WaitForSecondsRealtime(3);
        Assert.That(IsVisible("message-popup"), Is.True);
        Assert.That(_root.Q("message-popup").resolvedStyle.visibility, Is.EqualTo(Visibility.Visible));
        Assert.That(IsVisible("loot-window"), Is.False, "Without a group there is no loot.");
        Assert.That(IsVisible("turn-banner"), Is.False);

        Click(_root.Q<Button>("close-message-popup-button"));
        yield return null;
        Assert.That(_root.Q<Label>("turn-title").text, Does.StartWith("Sieg"));
        Assert.That(IsVisible("turn-banner") && IsVisible("back-to-menu-button"), Is.True);
    }

    [UnityTest]
    public IEnumerator AShieldCracksBreaksAndComesBack()
    {
        VisualElement shield = _root.Q("melee-shield-icon");
        Label value = _root.Q<Label>("melee-shield-label");
        BossController boss = _session.Boss;
        boss.ResetShields();
        boss.SetShield(ShieldType.Melee, 0);
        boss.IncreaseShield(ShieldType.Melee, 5);
        Assert.That(value.text, Is.EqualTo("5"));
        Assert.That(shield.ClassListContains(ShieldBanner.CrackedClass), Is.False);
        Assert.That(shield.ClassListContains(ShieldBanner.BrokenClass), Is.False);

        boss.DamageShield(ShieldType.Melee, 2);
        yield return new WaitForSecondsRealtime(3);
        Assert.That(value.text, Is.EqualTo("3"));
        Assert.That(shield.ClassListContains(ShieldBanner.CrackedClass), Is.True);
        Assert.That(shield.ClassListContains(ShieldBanner.ShatteredClass), Is.False);

        boss.DamageShield(ShieldType.Melee, 3);
        yield return new WaitForSecondsRealtime(3);
        Assert.That(value.text, Is.EqualTo("0"));
        Assert.That(shield.ClassListContains(ShieldBanner.ShatteredClass), Is.True);
        Assert.That(shield.ClassListContains(ShieldBanner.BrokenClass), Is.True);

        // New shields arrive whole and without an animation.
        boss.ResetShields();
        int start = boss.GetShield(ShieldType.Melee);
        Assert.That(value.text, Is.EqualTo(start.ToString()));
        Assert.That(shield.ClassListContains(ShieldBanner.CrackedClass), Is.False);
        Assert.That(shield.ClassListContains(ShieldBanner.BrokenClass), Is.EqualTo(start <= 0));
    }

    // White covers the lost health first, then the bar shrinks.
    [UnityTest]
    public IEnumerator TheHealthBarShowsTheLossBeforeItShrinks()
    {
        VisualElement bar = _root.Q("boss-health-bar"), fill = _root.Q("boss-health-fill"), loss = _root.Q("boss-health-loss");
        BossController boss = _session.Boss;
        for (int i = 0; i < 5; i++)
            yield return null;
        float full = bar.contentRect.width;
        Assert.That(fill.layout.width, Is.EqualTo(full).Within(1));

        boss.LoseHP(boss.MaxHP / 2);
        float share = (float)boss.CurrentHP / boss.MaxHP;
        for (float end = Time.realtimeSinceStartup + 3; loss.layout.width < full * (1 - share) - 1 && Time.realtimeSinceStartup < end;)
        {
            Assert.That(fill.layout.width, Is.EqualTo(full).Within(1), "The bar shrank before the loss was shown.");
            yield return null;
        }
        Assert.That(loss.layout.width, Is.EqualTo(full * (1 - share)).Within(2));

        yield return new WaitForSecondsRealtime(2);
        Assert.That(fill.layout.width, Is.EqualTo(full * share).Within(1));
        Assert.That(loss.layout.width, Is.EqualTo(0).Within(1));

        boss.Heal(boss.MaxHP);
        yield return new WaitForSecondsRealtime(0.2f);
        Assert.That(fill.layout.width, Is.EqualTo(full * share).Within(1), "The bar grew before the number was shown.");
        yield return new WaitForSecondsRealtime(1.5f);
        Assert.That(fill.layout.width, Is.EqualTo(full).Within(1));
    }

    // Red for lost health, green for healing, over the boss and over the hero.
    [UnityTest]
    public IEnumerator EveryChangeOfHealthPopsUpAsANumber()
    {
        BossController boss = _session.Boss;
        _session.Heroes.SetAutomatic(true);
        Player player = _session.Players[0];
        yield return null;
        VisualElement hero = _root.Q("hero"), fill = hero.Q(className: "health-bar-fill");
        float full = hero.Q("hero-vitals").contentRect.width;

        boss.LoseHP(7);
        _session.Heroes.Damage(player, 6);
        yield return new WaitForSecondsRealtime(0.5f);
        foreach ((string layer, string text) in new[] { ("boss-numbers", "-7"), ("hero-numbers", "-6") })
        {
            Label number = _root.Q(layer).Q<Label>("change-number");
            Assert.That(number.text, Is.EqualTo(text));
            Assert.That(number.ClassListContains("change-number--damage"), Is.True);
            Assert.That(number.resolvedStyle.opacity, Is.EqualTo(1).Within(0.05f));
        }
        Assert.That(fill.layout.width, Is.EqualTo(full).Within(1), "The bar shrinks after the number.");

        yield return new WaitForSecondsRealtime(2);
        Assert.That(_root.Q("boss-numbers").childCount + _root.Q("hero-numbers").childCount, Is.Zero);
        Assert.That(fill.layout.width, Is.EqualTo(full * player.Health / player.MaxHealth).Within(1));

        boss.Heal(3);
        _session.Heroes.Heal(player, 2);
        yield return null;
        yield return null;
        foreach ((string layer, string text) in new[] { ("boss-numbers", "+3"), ("hero-numbers", "+2") })
        {
            Label number = _root.Q(layer).Q<Label>("change-number");
            Assert.That(number.text, Is.EqualTo(text));
            Assert.That(number.ClassListContains("change-number--healing"), Is.True);
        }
    }

    [UnityTest]
    public IEnumerator EveryAttackHasItsAnimation([Values(DamageType.Melee, DamageType.Ranged, DamageType.Magic)] DamageType type,
        [Values] DamageSource source)
    {
        string picture = type == DamageType.Melee ? "attack-sword" : type == DamageType.Ranged ? "attack-arrow" : "attack-missile";
        VisualElement layer = _root.Q("attack-layer");
        for (int i = 0; i < 5; i++)
            yield return null;

        _session.Boss.TakeDamage(1, type, source: source);
        Assert.That(layer.Q(className: picture), Is.Not.Null);
        Assert.That(layer.Query(className: "attack-plus").ToList().Count > 0, Is.EqualTo(source == DamageSource.Support));

        yield return new WaitForSecondsRealtime(3);
        Assert.That(layer.childCount, Is.EqualTo(1), "Something of the animation is left.");
    }

    [UnityTest]
    public IEnumerator PlusSignsMoveWithTheAttack([Values(DamageType.Melee, DamageType.Ranged, DamageType.Magic)] DamageType type)
    {
        VisualElement layer = _root.Q("attack-layer");
        for (int i = 0; i < 5; i++)
            yield return null;

        _session.Boss.TakeDamage(1, type, source: DamageSource.Support);
        VisualElement plus = layer.Q(className: "attack-plus");
        yield return new WaitForSecondsRealtime(0.12f);
        Vector2 start = plus.worldBound.center;
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.That(plus.panel, Is.Not.Null, "The plus sign is already gone.");
        Assert.That(Vector2.Distance(start, plus.worldBound.center), Is.GreaterThan(60));
    }

    // The heroes stand below the boss, so an arrow that points down has turned around.
    [UnityTest]
    public IEnumerator ArrowsStickInTheBossWithTheirTip()
    {
        VisualElement layer = _root.Q("attack-layer");
        for (int i = 0; i < 5; i++)
            yield return null;

        _session.Boss.TakeDamage(1, DamageType.Ranged);
        VisualElement[] arrows = layer.Query(className: "attack-arrow").ToList().ToArray();
        yield return new WaitForSecondsRealtime((AttackView.ArrowFlight + 320) / 1000f);
        Assert.That(arrows, Is.Not.Empty);
        foreach (VisualElement arrow in arrows)
            Assert.That(Mathf.Sin(arrow.resolvedStyle.rotate.angle.ToRadians()), Is.LessThan(0), "An arrow points away from the boss.");
    }

    [UnityTest]
    public IEnumerator PoisonHasNoAttackAnimation()
    {
        yield return null;
        _session.Boss.TakeDamage(1, DamageType.Poison);
        Assert.That(_root.Q("attack-layer").childCount, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator ABlockedAttackDisappears()
    {
        for (int i = 0; i < 300 && !_session.IsPlanVisible; i++)
        {
            if (IsVisible("phase-popup"))
                Click(_root.Q<Button>("close-phase-popup-button"));
            yield return null;
        }
        BossController boss = _session.Boss;
        boss.PlannedAttacks.Clear();
        boss.Threaten(_session.Players[0], 0);
        boss.AddAttackBonusForPlayer(_session.Players[0], 5);
        VisualElement attack = _root.Q("player-row")[0].Q(className: "hero-attack");
        PlannedBossAttack planned = boss.GetPlannedAttack(_session.Players[0]);
        Assert.That(attack.ClassListContains("hero-value--hidden"), Is.False);

        boss.ReducePlayerAttackDamage(planned.Target, planned.Damage - 1);
        Assert.That(attack.ClassListContains("hero-value--hidden"), Is.False);
        boss.ReducePlayerAttackDamage(planned.Target, 1);
        Assert.That(attack.ClassListContains("hero-value--hidden"), Is.True);
        Assert.That(_root.Q("player-row")[0].Q(className: "hero-status").ClassListContains("hero-value--hidden"), Is.True);
    }

    [UnityTest]
    public IEnumerator DefeatNeedsAConfirmation()
    {
        Button button = _root.Q<Button>("report-defeat-button");
        Click(button);
        yield return null;
        Assert.That(_session.IsGameOver, Is.False);
        Click(button);
        yield return null;
        Assert.That(_session.Outcome, Is.EqualTo(GameOutcome.Defeat));
        Assert.That(IsVisible("report-defeat-button"), Is.False);
    }

    [UnityTest]
    public IEnumerator TheHudSurvivesBeingDisabled()
    {
        var hud = Object.FindAnyObjectByType<GameHUD>();
        hud.enabled = false;
        yield return null;
        hud.enabled = true;
        yield return null;

        Assert.That(_root.Q("player-row").childCount, Is.EqualTo(_session.Players.Count));
        Assert.That(IsVisible("phase-popup"), Is.EqualTo(_session.Dialogs.HasActivePhasePopup));
        Click(_root.Q<Button>("close-phase-popup-button"));
        for (int i = 0; i < 5; i++)
            yield return null;
        Assert.That(_session.CurrentPhase, Is.EqualTo(GamePhase.Shield), "One click must advance exactly one phase.");
    }

    [UnityTest]
    public IEnumerator HeroTrackingCanBeSwitchedOnInTheSettings()
    {
        Player player = _session.Players[0];
        Button vitals = _root.Q<Button>("hero-vitals");
        Assert.That(IsVisible("settings-popup"), Is.False);
        Assert.That(IsVisible("hero-vitals"), Is.False);

        Click(_root.Q<Button>("settings-button"));
        yield return null;
        Assert.That(IsVisible("settings-popup"), Is.True);
        Assert.That(IsVisible("start-health-section"), Is.False);

        Click(_root.Q<Button>("track-automatic-button"));
        yield return null;
        Assert.That(_session.Heroes.IsAutomatic, Is.True);
        Assert.That(IsVisible("start-health-section"), Is.True);
        Click(_root.Q("start-health-rows").Q<Button>("stepper-plus"));
        Click(_root.Q<Button>("close-settings-button"));
        yield return null;
        Assert.That(IsVisible("settings-popup"), Is.False);
        Label health = vitals.Q<Label>();
        Assert.That(health.text, Is.EqualTo("25 / 25"));
        Assert.That(_root.Q("hero-numbers").childCount, Is.Zero, "A new starting health is no healing.");

        Click(vitals);
        yield return null;
        Assert.That(IsVisible("hero-editor-popup"), Is.True);
        Click(_root.Q("health-stepper").Q<Button>("stepper-minus"));
        Click(_root.Q("poison-stepper").Q<Button>("stepper-plus"));
        Click(_root.Q<Button>("close-hero-editor-button"));
        yield return null;
        Assert.That(IsVisible("hero-editor-popup"), Is.False);
        Assert.That(player.Health, Is.EqualTo(24));
        Assert.That(health.text, Is.EqualTo("24 / 25"));
        VisualElement tokens = _root.Q("hero-tokens");
        Assert.That(tokens.childCount, Is.EqualTo(1));
        Assert.That(tokens[0].ClassListContains("art-status-poison"), Is.True);
        Assert.That(tokens[0].Q<Label>().text, Is.EqualTo("1"));
        Assert.That(tokens.worldBound.Overlaps(vitals.worldBound), Is.False);

        Click(_root.Q<Button>("track-manual-button"));
        yield return null;
        Assert.That(IsVisible("hero-vitals"), Is.False);
        Assert.That(IsVisible("hero-tokens"), Is.False);
    }

    [UnityTest]
    public IEnumerator ShieldsAndAttacksArriveAnimated()
    {
        VisualElement shield = _root.Q("melee-shield-icon"), last = _root.Q("magic-shield-icon");
        Assert.That(shield.resolvedStyle.opacity, Is.Zero);
        for (int i = 0; i < 300 && !_session.IsPlanVisible; i++)
        {
            if (IsVisible("phase-popup"))
                Click(_root.Q<Button>("close-phase-popup-button"));
            yield return null;
        }
        Assert.That(last.ClassListContains(ShieldView.AbsentClass), Is.True, "The shields arrive one after another.");
        yield return new WaitForSecondsRealtime(2);
        Assert.That(new[] { shield, last }.All(icon => icon.resolvedStyle.opacity == 1 && !icon.ClassListContains(ShieldView.AbsentClass)), Is.True);
        VisualElement attack = _root.Q("player-row")[0].Q(className: "hero-attack");
        if (!attack.ClassListContains("hero-value--hidden"))
            Assert.That(attack.resolvedStyle.opacity, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator TheNextCardConfirmsAMessageAndSymbolsAreShown()
    {
        for (int i = 0; i < 2000 && _session.CurrentPhase != GamePhase.Action; i++)
        {
            if (_session.CurrentPhase == GamePhase.Shield && IsVisible("phase-popup"))
                Assert.That(IsVisible("phase-popup-symbol") && _root.Q("phase-popup-symbol").ClassListContains("symbol-shield"), Is.True);
            if (IsVisible("message-popup"))
                Click(_root.Q<Button>("close-message-popup-button"));
            else if (IsVisible("phase-popup"))
                Click(_root.Q<Button>("close-phase-popup-button"));
            yield return null;
        }
        Click(_root.Q("player-row")[0]);
        yield return null;

        var reader = Object.FindAnyObjectByType<QRCodeReader>();
        reader.Report("no-such-card");
        yield return null;
        Assert.That(IsVisible("message-popup") && IsVisible("next-card-hint"), Is.True);
        Assert.That(IsVisible("message-popup-symbol"), Is.False);
        Assert.That(reader.IsScanningEnabled, Is.True);

        string support = Resources.LoadAll<CardData>("Cards").First(card => card.effects.Count == 1
            && card.effects[0] is SupportCardEffect).qrId;
        reader.Report(support);
        yield return null;
        Assert.That(IsVisible("message-popup"), Is.True);
        Assert.That(_root.Q<Label>("message-popup-text").text, Does.StartWith("Wirkt nur"));

        _session.Dialogs.RequestMessage("Gegenschlag", "Der Boss schlägt zurück.", BossSymbol.Reaction);
        yield return null;
        Assert.That(IsVisible("message-popup-symbol"), Is.True);
        Assert.That(IsVisible("next-card-hint"), Is.False);
        Assert.That(_root.Q("message-popup-symbol").resolvedStyle.backgroundImage.texture, Is.Not.Null);
    }

    [UnityTest]
    public IEnumerator MessagesAndCameraPictureCanBeReduced()
    {
        Click(_root.Q<Button>("settings-button"));
        Click(_root.Q<Button>("messages-necessary-button"));
        Click(_root.Q<Button>("camera-hide-button"));
        Click(_root.Q<Button>("close-settings-button"));
        yield return null;
        Assert.That(_session.OnlyNecessaryMessages, Is.True);
        Assert.That(new GameSettings().ShowCameraPicture, Is.False);
        Assert.That(IsVisible("camera-panel"), Is.True, "The camera is off, so the players must be able to start it.");

        Click(_root.Q<Button>("close-phase-popup-button"));
        for (int i = 0; i < 2000 && _session.CurrentPhase != GamePhase.Action; i++)
        {
            if (IsVisible("message-popup"))
                Click(_root.Q<Button>("close-message-popup-button"));
            Assert.That(_session.Dialogs.HasActivePhasePopup && _session.CurrentPhase != GamePhase.Action, Is.False);
            yield return null;
        }
        Click(_root.Q("player-row")[0]);
        yield return null;

        // The card stays in front of the camera and must count only once.
        string card = Resources.LoadAll<CardData>("Cards").First(candidate => candidate.effects.Count == 1
            && candidate.effects[0] is AttackCardEffect attack && attack.damageType == DamageType.Melee).qrId;
        var reader = Object.FindAnyObjectByType<QRCodeReader>();
        int actions = _session.Players[0].ActionsRemaining;
        for (int i = 0; i < 5; i++)
        {
            reader.Report(card);
            for (int k = 0; k < 20 && IsVisible("message-popup"); k++)
            {
                Click(_root.Q<Button>("close-message-popup-button"));
                yield return null;
            }
            yield return null;
        }
        Assert.That(_session.Players[0].ActionsRemaining, Is.EqualTo(actions - 1));
        Assert.That(GameObject.Find("ScanSound").GetComponent<AudioSource>().clip.length, Is.GreaterThan(0.1f));
    }

    // Common and small phones and a tablet, in both orientations.
    [UnityTest]
    public IEnumerator TheHudFitsPhonesAndTablets(
        [Values("390x844", "360x640", "844x390", "640x360", "768x1024", "1024x768", "960x600")] string size, [Values] bool trackHeroes)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        Object.FindAnyObjectByType<GameManager>().Settings.TrackHeroes = trackHeroes;
        var texture = new RenderTexture(parts[0], parts[1], 24);
        Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = texture;
        for (int i = 0; i < 5; i++)
            yield return null;

        Click(_root.Q<Button>("close-phase-popup-button"));
        for (int i = 0; i < 5; i++)
            yield return null;

        Rect screen = _root.worldBound;
        string[] names = { "boss-health-bar", "camera-panel", "melee-shield-icon", "magic-shield-icon", "hero", "round-panel", "report-defeat-button", "boss-health", "settings-button" };
        foreach (string name in names)
        {
            Rect area = _root.Q(name).worldBound;
            Assert.That(area.xMin >= -1 && area.xMax <= screen.width + 1 && area.yMin >= -1 && area.yMax <= screen.height + 1,
                Is.True, $"{name} {area} leaves the screen {screen}");
        }
        for (int i = 0; i < names.Length; i++)
            for (int k = i + 1; k < names.Length; k++)
                Assert.That(_root.Q(names[i]).worldBound.Overlaps(_root.Q(names[k]).worldBound), Is.False, $"{names[i]} covers {names[k]}");

        // The windows must stay on the screen including their close buttons.
        foreach ((string open, string close) in new[] { ("settings-button", "close-settings-button"), ("hero-vitals", "close-hero-editor-button") })
        {
            if (!trackHeroes && open == "hero-vitals")
                continue;

            Click(_root.Q<Button>(open));
            for (int i = 0; i < 5; i++)
                yield return null;
            VisualElement button = _root.Q(close);
            foreach (Rect area in new[] { button.worldBound, button.parent.worldBound })
                Assert.That(area.xMin >= -1 && area.xMax <= screen.width + 1 && area.yMin >= -1 && area.yMax <= screen.height + 1,
                    Is.True, $"{close} {area} leaves the screen {screen}");
            Click((Button)button);
        }
    }

    // Every answer can be reached, even if it is as long as the text of a curse.
    [UnityTest]
    public IEnumerator QuestionsFitTheScreen([Values("540x960", "360x640", "960x440", "640x360", "1024x768", "1920x1080")] string size)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = new RenderTexture(parts[0], parts[1], 24);
        Click(_root.Q<Button>("close-phase-popup-button"));
        for (int i = 0; i < 5; i++)
            yield return null;

        const string Fire = "Maximilian-Leo: Decke die oberste Karte deines Nachziehstapels auf (Feuermarker 1 von 2).\n" +
            "Entferne sie für den restlichen Bosskampf aus dem Spiel, oder lege sie ab und verliere 2 Leben.";
        yield return CheckQuestion(size, Fire, needsNoScrolling: true, "Karte entfernen", "2 Leben verlieren");
        yield return CheckQuestion(size, "Welche Statusmarke nimmst du dir?", needsNoScrolling: true, Player.TokenTypes.Select(GameText.GetName).ToArray());
        string[] curses = Resources.LoadAll<CurseCardData>("ReferenceCards").Select(curse => curse.EffectText)
            .OrderByDescending(text => text.Length).Take(4).ToArray();
        Assert.That(curses.Length, Is.EqualTo(4));
        yield return CheckQuestion(size, "Maximilian-Leo: Welchen Fluch wirst du los?", needsNoScrolling: false, curses);
    }

    private IEnumerator CheckQuestion(string size, string text, bool needsNoScrolling, params string[] options)
    {
        _session.Dialogs.RequestChoice("Frage", text, options);
        for (int i = 0; i < 5; i++)
            yield return null;

        var scroll = _root.Q<ScrollView>("message-popup-scroll");
        Rect banner = _root.Q("message-popup").worldBound, label = _root.Q("message-popup-text").worldBound;
        AssertInside(_root.worldBound, banner, $"{size}: the banner");
        AssertInside(banner, scroll.worldBound, $"{size}: the answers");
        Assert.That(label.yMax, Is.LessThanOrEqualTo(scroll.worldBound.yMin + 1), $"{size}: the answers cover the question.");
        foreach (VisualElement option in _root.Q("message-popup-options").Children())
        {
            if (!needsNoScrolling)
            {
                scroll.ScrollTo(option);
                yield return null;
                yield return null;
            }
            AssertInside(scroll.contentViewport.worldBound, option.worldBound, $"{size}: {((Button)option).text}");
        }
    }

    private static void AssertInside(Rect outer, Rect inner, string name) =>
        Assert.That(inner.height > 0 && inner.xMin >= outer.xMin - 1 && inner.xMax <= outer.xMax + 1 && inner.yMin >= outer.yMin - 1 && inner.yMax <= outer.yMax + 1,
            Is.True, $"{name} {inner} leaves {outer}");

    private bool IsVisible(string name) => _root.Q(name).resolvedStyle.display == DisplayStyle.Flex;

    private static void Click(VisualElement element)
    {
        if (element is Button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = element;
            element.SendEvent(submit);
            return;
        }

        using var click = ClickEvent.GetPooled();
        click.target = element;
        element.SendEvent(click);
    }
}
