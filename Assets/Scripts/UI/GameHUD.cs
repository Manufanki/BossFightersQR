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

    private enum Layout { Default, Portrait, PhoneLandscape }

    // Wide screens lower than this (in units of 1/96 inch) are phones or the small desktop web page.
    private const float PhoneHeight = 650f;

    private readonly List<HudView> _views = new List<HudView>();
    private PanelRenderer _panelRenderer;
    private VisualElement _root;
    private int _uiVersion = -1;
    private PanelScaleMode _defaultScaleMode;
    private Vector2Int _defaultResolution;
    private Layout _layout;

    private void Awake()
    {
        _panelRenderer = GetComponent<PanelRenderer>();

        if (_panelRenderer.panelSettings == null)
            _panelRenderer.panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
        else
            // The scaling changes with the layout; never touch the asset.
            _panelRenderer.panelSettings = Instantiate(_panelRenderer.panelSettings);
        _defaultScaleMode = _panelRenderer.panelSettings.scaleMode;
        _defaultResolution = _panelRenderer.panelSettings.referenceResolution;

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
        ApplyLayout();
        if (isActiveAndEnabled)
            BuildViews();
    }

    private void Update()
    {
        // Tests render into a texture instead of the screen.
        RenderTexture target = _panelRenderer.panelSettings.targetTexture;
        Layout layout = target != null
            ? ChooseLayout(target.width, target.height, 96f)
            : ChooseLayout(Screen.width, Screen.height, Screen.dpi);
        if (layout == _layout)
            return;

        _layout = layout;
        ApplyLayout();
    }

    private static Layout ChooseLayout(int width, int height, float dpi)
    {
        if (height > width)
            return Layout.Portrait;

        float unscaledHeight = dpi > 0f ? height * 96f / dpi : height;
        return unscaledHeight < PhoneHeight ? Layout.PhoneLandscape : Layout.Default;
    }

    private void ApplyLayout()
    {
        // The default keeps the scaling of the asset. Phones always show the same width.
        PanelSettings settings = _panelRenderer.panelSettings;
        settings.scaleMode = _layout == Layout.Default ? _defaultScaleMode : PanelScaleMode.ScaleWithScreenSize;
        settings.referenceResolution = _layout switch
        {
            Layout.Portrait => portraitResolution,
            Layout.PhoneLandscape => phoneLandscapeResolution,
            _ => _defaultResolution
        };
        _root?.EnableInClassList("portrait", _layout == Layout.Portrait);
        _root?.EnableInClassList("phone-landscape", _layout == Layout.PhoneLandscape);
    }

    private void OnEnable() => BuildViews();

    private void OnDisable() => ReleaseViews();

    private void BuildViews()
    {
        ReleaseViews();
        if (_root == null || gameManager == null)
            return;

        GameSession session = gameManager.Session;
        _views.Add(new BossView(_root, session));
        _views.Add(new ShieldView(_root, session));
        var heroEditor = new HeroEditorView(_root, session);
        _views.Add(heroEditor);
        _views.Add(new PlayerRowView(_root, session, heroEditor.Open));
        _views.Add(new FightStatusView(_root, session));
        _views.Add(new CardInputView(_root, session));
        _views.Add(new CameraView(_root, session, gameManager.QrCodeReader));
        _views.Add(new DialogView(_root, session));
        _views.Add(new SettingsView(_root, session, gameManager.Settings));
    }

    private void ReleaseViews()
    {
        foreach (HudView view in _views)
            view.Dispose();
        _views.Clear();
    }
}
