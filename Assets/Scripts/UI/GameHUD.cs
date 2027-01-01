using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Connects the HUD views to the running fight. Views are rebuilt whenever PanelRenderer
// reloads its UI tree and released while the HUD is disabled.
[RequireComponent(typeof(PanelRenderer))]
public class GameHUD : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [Tooltip("Reference width and height for screens that are taller than wide, e.g. phones.")]
    [SerializeField] private Vector2Int portraitResolution = new Vector2Int(540, 960);
    [Tooltip("Reference width and height for phones held sideways.")]
    [SerializeField] private Vector2Int phoneLandscapeResolution = new Vector2Int(960, 440);

    private readonly List<UiView> _views = new List<UiView>();
    private PanelRenderer _panelRenderer;
    private ResponsivePanel _panel;
    private VisualElement _root;
    private int _uiVersion = -1;

    private void Awake()
    {
        _panelRenderer = GetComponent<PanelRenderer>();
        _panel = new ResponsivePanel(_panelRenderer, portraitResolution, phoneLandscapeResolution);

        if (gameManager == null)
            Debug.LogError("[GameHUD] No GameManager assigned; HUD will not update.");

        _panelRenderer.RegisterUIReloadCallback(HandleUIReload);
    }

    private void OnDestroy()
    {
        _panelRenderer.UnregisterUIReloadCallback(HandleUIReload);
    }

    private void HandleUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
    {
        if (_uiVersion == version)
            return;

        _uiVersion = version;
        _root = root;
        _panel.SetRoot(root);
        UiTexts.Translate(root);
        if (isActiveAndEnabled)
            BuildViews();
    }

    private void Update() => _panel.Update();

    private void OnEnable() => BuildViews();

    private void OnDisable() => ReleaseViews();

    private void BuildViews()
    {
        ReleaseViews();
        if (_root == null || gameManager == null)
            return;

        GameSession session = gameManager.Session;
        IFightControl control = gameManager.Control;
        var hits = new HitClock();
        _views.Add(new AttackView(_root, session, hits));
        _views.Add(new BossView(_root, session, hits));
        _views.Add(new BossBodyView(_root, session));
        _views.Add(new ShieldView(_root, session, control, hits));
        var heroEditor = new HeroEditorView(_root, session, control);
        _views.Add(heroEditor);
        var hand = new HandView(_root, session, control);
        _views.Add(hand);
        _views.Add(new CardChoiceView(_root, session, control));
        _views.Add(new PlayerRowView(_root, session, control, heroEditor.Open, hand.Open));
        _views.Add(new FightStatusView(_root, session, control));
        _views.Add(new TurnBannerView(_root, session, control));
        _views.Add(new CardInputView(_root, session, control));
        _views.Add(new CameraView(_root, gameManager.QrCodeReader, gameManager.Settings));
        _views.Add(new DialogView(_root, session, control));
        // Last, because it covers the result while the boss falls.
        _views.Add(new VictoryView(_root, session, control, hits, () => gameManager.Loot));
        _views.Add(new SettingsView(_root, gameManager.Settings, () => session.Players, control.IsOnline));
        _views.Add(new OnlineStatusView(_root, control as OnlineFight, session));
    }

    private void ReleaseViews()
    {
        foreach (UiView view in _views)
            view.Dispose();
        _views.Clear();
    }
}
