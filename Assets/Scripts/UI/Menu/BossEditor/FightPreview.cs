using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// The real fight screen as a picture inside the editor: a fight with two heroes that waits at the
// moment somebody wants to see. It has its own panel, which only draws while it is shown.
[RequireComponent(typeof(PanelRenderer))]
public sealed class FightPreview : MonoBehaviour
{
    [TextSource] private static readonly (string Name, Vector2Int Size)[] Devices =
    {
        ("Handy", new Vector2Int(540, 960)), ("Quer", new Vector2Int(960, 440)), ("PC", new Vector2Int(1280, 720))
    };
    // Parts of the fight screen that only make sense in a fight.
    private static readonly string[] Unused = { "camera-panel", "settings-button", "report-defeat-button", "hand-panel", "hero-editor-popup" };
    private const int MostSteps = 200;

    private readonly List<UiView> _views = new List<UiView>();
    private Func<IReadOnlyList<Player>> _createPlayers;
    private PanelRenderer _renderer;
    private ResponsivePanel _panel;
    private RenderTexture _texture;
    private VisualElement _root;
    private int _uiVersion = -1;
    private Image _image;
    private VisualElement _controls;
    private Label _note;
    private int? _chosenDevice;
    private int _device;
    private BossData _copy;
    private Action _restart;
    private bool _isWaiting;

    // The fight on the picture, or null.
    public GameSession Session { get; private set; }

    public static FightPreview Create(VisualTreeAsset screen, PanelSettings settings, Func<IReadOnlyList<Player>> createPlayers)
    {
        // Inactive, so nothing is drawn before somebody looks.
        var owner = new GameObject("Fight Preview");
        owner.SetActive(false);
        var renderer = owner.AddComponent<PanelRenderer>();
        renderer.panelSettings = settings;
        renderer.visualTreeAsset = screen;
        var preview = owner.AddComponent<FightPreview>();
        preview._createPlayers = createPlayers;
        return preview;
    }

    private void Awake()
    {
        _renderer = GetComponent<PanelRenderer>();
        _panel = new ResponsivePanel(_renderer, new Vector2Int(540, 960), new Vector2Int(960, 440));
        // The picture lies over the whole menu as an unseen layer. Without this it would swallow every tap.
        _renderer.panelSettings.SetScreenToPanelSpaceFunction(_ => new Vector2(float.NaN, float.NaN));
        ShowSize();
        _renderer.RegisterUIReloadCallback(HandleUIReload);
    }

    private void OnDestroy()
    {
        if (_renderer != null)
            _renderer.UnregisterUIReloadCallback(HandleUIReload);
        StopFight();
        if (_texture != null)
            Destroy(_texture);
    }

    private void HandleUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
    {
        if (_uiVersion == version)
            return;
        _uiVersion = version;
        _root = root;
        _panel.SetRoot(root);
        _isWaiting = true;
    }

    private void Update()
    {
        _panel.Update();
        if (!_isWaiting || _root == null || !IsVisible())
            return;
        _isWaiting = false;
        _restart?.Invoke();
    }

    // On phones the picture only shows after a tap on the eye. Until then there is no fight to run.
    private bool IsVisible()
    {
        for (VisualElement element = _image; element != null; element = element.parent)
            if (element.resolvedStyle.display == DisplayStyle.None)
                return false;
        return true;
    }

    // Puts the picture with its buttons into a page of the editor.
    public void AddTo(VisualElement parent)
    {
        // At first the picture has the shape of the screen in use.
        bool isLandscapePhone = false;
        for (VisualElement element = parent; element != null; element = element.parent)
            isLandscapePhone |= element.ClassListContains("phone-landscape");
        int device = _chosenDevice ?? (isLandscapePhone ? 1 : 0);
        bool hasChanged = device != _device;
        _device = device;
        if (hasChanged && _panel != null)
            ShowSize();
        EditorParts.Options(parent, null, Devices.Select(device => Texts.Get(device.Name)).ToArray(), _device, chosen =>
        {
            _device = chosen;
            _chosenDevice = chosen;
            if (_panel != null)
                ShowSize();
        });
        _image = new Image { scaleMode = ScaleMode.ScaleToFit, image = _texture, name = "fight-preview" };
        _image.AddToClassList("ed-fight");
        // Before the fight begins, the screen has nothing to show.
        _image.visible = Session != null;
        parent.Add(_image);
        _note = EditorParts.Text(parent, "ed-hint", string.Empty);
        _controls = EditorParts.Box("ed-buttons", parent);
    }

    private void ShowSize()
    {
        Vector2Int size = Devices[_device].Size;
        RenderTexture old = _texture;
        _texture = new RenderTexture(size.x, size.y, 24);
        _renderer.panelSettings.targetTexture = _texture;
        _panel.Update();
        if (old != null)
            Destroy(old);
        if (_image != null)
            _image.image = _texture;
    }

    // The boss at the start of the actions, in one of its states, or while it uses an ability.
    public void Show(BossData boss, BossTrigger ability, string form = null, IReadOnlyList<BossCondition> conditions = null)
    {
        int index = ability != null ? boss.modularTriggers.IndexOf(ability) : -1;
        _restart = () => StartFight(boss, index, form, conditions);
        _isWaiting = true;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        _restart = null;
        StopFight();
        gameObject.SetActive(false);
    }

    private void StopFight()
    {
        foreach (UiView view in _views)
            view.Dispose();
        _views.Clear();
        Session = null;
        if (_copy != null)
            Destroy(_copy);
        _copy = null;
    }

    private void StartFight(BossData boss, int ability, string form, IReadOnlyList<BossCondition> conditions)
    {
        StopFight();
        string problem = string.Empty;
        try
        {
            // The fight keeps its boss while the editor goes on changing the original.
            _copy = Instantiate(boss);
            BossTrigger trigger = ability >= 0 ? _copy.modularTriggers[ability] : null;
            _copy.modularTriggers.Clear();
            // States the display waits for.
            form ??= conditions?.OfType<BossFormCondition>().FirstOrDefault(condition => !condition.isNot)?.form;
            if (form != null)
                _copy.startForm = form;
            Session = new GameSession(new GameSetup { Boss = _copy, Players = _createPlayers(), Cards = new List<CardData>(), TrackHeroes = true });
            Session.Start();
            SkipTo(GamePhase.Action);
            if (trigger != null)
                Session.TryAbility(trigger);
        }
        catch (Exception exception) when (!(exception is OutOfMemoryException))
        {
            // Half-finished bosses are normal here; the check lists what is missing.
            Debug.Log($"[FightPreview] {exception}");
            problem = Texts.Get("Der Boss ist noch nicht vollständig, darum fehlt die Vorschau.");
            StopFight();
        }
        if (_note != null)
            _note.text = problem;
        // The panel needs a moment to draw the new fight.
        if (_image != null)
            _image.schedule.Execute(() => _image.visible = Session != null).StartingIn(100);
        if (Session != null)
            BuildViews();
        ShowControls();
    }

    // Nobody plays here, so every message and question on the way gets the first answer.
    private void SkipTo(GamePhase phase)
    {
        for (int i = 0; i < MostSteps && !Session.IsGameOver; i++)
        {
            if (Session.Dialogs.IsStartPlayerSelectionActive)
                Session.HandlePlayerPanelClicked(Session.Players[0]);
            else if (Session.Dialogs.IsChoosing)
                Session.ChooseOption(0);
            else if (Session.Dialogs.HasActiveMessagePopup)
                Session.DismissMessagePopup();
            else if (Session.CurrentPhase == phase && Session.CurrentPlayer != null && !Session.Dialogs.HasActivePhasePopup)
                return;
            else if (Session.Dialogs.HasActivePhasePopup)
                Session.DismissPhasePopup();
            else
                Session.Tick();
        }
    }

    private void BuildViews()
    {
        var control = new LocalFightControl(Session);
        var hits = new HitClock();
        _views.Add(new AttackView(_root, Session, hits));
        _views.Add(new BossView(_root, Session, hits));
        _views.Add(new BossBodyView(_root, Session));
        _views.Add(new ShieldView(_root, Session, control, hits));
        _views.Add(new PlayerRowView(_root, Session, control, _ => { }, _ => { }));
        _views.Add(new FightStatusView(_root, Session, control));
        _views.Add(new TurnBannerView(_root, Session, control));
        _views.Add(new DialogView(_root, Session, control));
        foreach (string name in Unused)
            if (_root.Q(name) is VisualElement element)
                element.style.display = DisplayStyle.None;
    }

    // Instead of taps on the picture.
    private void ShowControls()
    {
        if (_controls == null)
            return;
        _controls.Clear();
        if (Session == null)
            return;

        void Add(string text, Action onClick, string name) => EditorParts.Button(_controls, text, "ed-button", () =>
        {
            onClick();
            ShowControls();
        }, name);
        if (Session.Dialogs.IsChoosing)
            for (int i = 0; i < Session.Dialogs.ActiveOptions.Count; i++)
            {
                int index = i;
                Add(Session.Dialogs.ActiveOptions[i], () => Session.ChooseOption(index), "preview-option");
            }
        else if (Session.Dialogs.HasActiveMessagePopup && !Session.IsGameOver)
            Add(Texts.Get("Ausprobieren"), Session.DismissMessagePopup, "preview-try");
        Add(Texts.Get("Von vorn"), () => _isWaiting = true, "preview-restart");
    }
}
