using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Connects the HUD views to the running fight. Views are rebuilt whenever PanelRenderer
// reloads its UI tree and released while the HUD is disabled.
[RequireComponent(typeof(PanelRenderer))]
public class GameHUD : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;

    private readonly List<HudView> _views = new List<HudView>();
    private PanelRenderer _panelRenderer;
    private VisualElement _root;
    private int _uiVersion = -1;

    private void Awake()
    {
        _panelRenderer = GetComponent<PanelRenderer>();

        if (_panelRenderer.panelSettings == null)
            _panelRenderer.panelSettings = ScriptableObject.CreateInstance<PanelSettings>();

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
        if (isActiveAndEnabled)
            BuildViews();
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
        _views.Add(new PlayerRowView(_root, session));
        _views.Add(new FightStatusView(_root, session));
        _views.Add(new CardInputView(_root, session));
        _views.Add(new DialogView(_root, session));
    }

    private void ReleaseViews()
    {
        foreach (HudView view in _views)
            view.Dispose();
        _views.Clear();
    }
}
