using UnityEngine;
using UnityEngine.UIElements;

// Scales a panel for phones, tablets and desktops and marks the layout as a USS class on the
// root: "portrait", "phone-landscape" or none of them, and "wide" for everything but portrait.
public sealed class ResponsivePanel
{
    private enum Layout { Default, Portrait, PhoneLandscape }

    // Wide screens lower than this (in units of 1/96 inch) are phones or the small desktop web page.
    private const float PhoneHeight = 650f;

    private readonly PanelSettings _settings;
    private readonly PanelScaleMode _defaultScaleMode;
    private readonly PanelScreenMatchMode _defaultMatchMode;
    private readonly Vector2Int _defaultResolution;
    private readonly Vector2Int _portraitResolution;
    private readonly Vector2Int _phoneLandscapeResolution;
    private VisualElement _root;
    private Layout _layout;

    public ResponsivePanel(PanelRenderer panelRenderer, Vector2Int portraitResolution, Vector2Int phoneLandscapeResolution)
    {
        // The scaling changes with the layout; never touch the asset.
        _settings = panelRenderer.panelSettings == null
            ? ScriptableObject.CreateInstance<PanelSettings>()
            : Object.Instantiate(panelRenderer.panelSettings);
        panelRenderer.panelSettings = _settings;
        _defaultScaleMode = _settings.scaleMode;
        _defaultMatchMode = _settings.screenMatchMode;
        _defaultResolution = _settings.referenceResolution;
        _portraitResolution = portraitResolution;
        _phoneLandscapeResolution = phoneLandscapeResolution;
    }

    // Call when the UI tree was loaded or reloaded.
    public void SetRoot(VisualElement root)
    {
        _root = root;
        _layout = ChooseLayout();
        Apply();
    }

    // Call every frame; reacts to a turned device or a resized window.
    public void Update()
    {
        Layout layout = ChooseLayout();
        if (layout == _layout)
            return;

        _layout = layout;
        Apply();
    }

    // Tests render into a texture instead of the screen.
    private Layout ChooseLayout()
    {
        RenderTexture target = _settings.targetTexture;
        return target != null
            ? ChooseLayout(target.width, target.height, 96f)
            : ChooseLayout(Screen.width, Screen.height, Screen.dpi);
    }

    private static Layout ChooseLayout(int width, int height, float dpi)
    {
        if (height > width)
            return Layout.Portrait;

        float unscaledHeight = dpi > 0f ? height * 96f / dpi : height;
        return unscaledHeight < PhoneHeight ? Layout.PhoneLandscape : Layout.Default;
    }

    private void Apply()
    {
        // The default keeps the scaling of the asset. Other screens always show at least the
        // reference width and height.
        bool isDefault = _layout == Layout.Default;
        _settings.scaleMode = isDefault ? _defaultScaleMode : PanelScaleMode.ScaleWithScreenSize;
        _settings.screenMatchMode = isDefault ? _defaultMatchMode : PanelScreenMatchMode.Expand;
        _settings.referenceResolution = _layout switch
        {
            Layout.Portrait => _portraitResolution,
            Layout.PhoneLandscape => _phoneLandscapeResolution,
            _ => _defaultResolution
        };
        _root?.EnableInClassList("portrait", _layout == Layout.Portrait);
        _root?.EnableInClassList("wide", _layout != Layout.Portrait);
        _root?.EnableInClassList("phone-landscape", _layout == Layout.PhoneLandscape);
    }
}
