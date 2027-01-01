using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// The window to put a monster together from body parts, or to let the dice do it.
public sealed class MonsterBuilder : UiView
{
    private const string ChosenClass = "mb-tile--chosen";
    // The part of the picture that the preview shows.
    private static readonly Rect View = new Rect(0, 130, 800, 1060);
    private static readonly Vector2Int PreviewSize = new Vector2Int(640, 848);
    private const int TileSize = 144;
    private static readonly Color TileColor = new Color(0.36f, 0.42f, 0.46f);

    private readonly Func<MonsterLook, BossData> _getScene;
    private readonly VisualElement _window;
    private readonly VisualElement _picture;
    private readonly VisualElement _tabs;
    private readonly ScrollView _choices;
    private readonly List<(Button Button, Action Build)> _pages = new List<(Button, Action)>();
    private readonly List<RenderTexture> _tiles = new List<RenderTexture>();
    private readonly IRandom _random = new SystemRandom();

    private RenderTexture _preview;
    private MonsterLook _look;
    private Action<MonsterLook> _onDone;
    private int _page;
    private int _build;

    public bool IsOpen => _look != null;
    public MonsterLook Look => _look;

    public MonsterBuilder(VisualElement root, Func<MonsterLook, BossData> getScene)
    {
        _getScene = getScene;
        _window = root.Q("monster-builder");
        _picture = root.Q("monster-preview");
        _tabs = root.Q("monster-tabs");
        _choices = root.Q<ScrollView>("monster-choices");
        BindClick(root.Q<Button>("monster-roll-button"), Roll);
        BindClick(root.Q<Button>("monster-cancel-button"), Close);
        BindClick(root.Q<Button>("monster-done-button"), () =>
        {
            MonsterLook look = _look;
            Action<MonsterLook> onDone = _onDone;
            Close();
            onDone(look);
        });
        Bind(CreatePages, Close);
    }

    // Without a monster the dice make the first one.
    public void Open(MonsterLook look, Action<MonsterLook> onDone)
    {
        Close();
        _look = look?.Copy() ?? MonsterMaker.Create(_random);
        _onDone = onDone;
        _preview = new RenderTexture(PreviewSize.x, PreviewSize.y, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        _picture.style.backgroundImage = Background.FromRenderTexture(_preview);
        SetVisible(_window, true);
        ShowMonster();
        Show(0);
    }

    public void Close()
    {
        SetVisible(_window, false);
        if (_look == null)
            return;
        _look = null;
        _onDone = null;
        ClearChoices();
        _picture.style.backgroundImage = StyleKeyword.Null;
        Release(_preview);
    }

    private void CreatePages()
    {
        _tabs.Clear();
        _pages.Clear();
        AddParts(Texts.Get("Kopf"), MonsterSlot.Head);
        AddParts(Texts.Get("Augen"), MonsterSlot.Eyes);
        AddParts(Texts.Get("Mund"), MonsterSlot.Mouth);
        AddParts(Texts.Get("Ohren"), MonsterSlot.Ears);
        AddParts(Texts.Get("Kopfschmuck"), MonsterSlot.Top);
        AddParts(Texts.Get("Körper"), MonsterSlot.Body);
        AddParts(Texts.Get("Muster"), MonsterSlot.Pattern);
        AddParts(Texts.Get("Arme"), MonsterSlot.Arm);
        AddParts(Texts.Get("Zweiter Arm"), MonsterSlot.SecondArm);
        AddParts(Texts.Get("Beine"), MonsterSlot.Leg);
        AddParts(Texts.Get("Rücken"), MonsterSlot.Back);
        AddParts(Texts.Get("Schwanz"), MonsterSlot.Tail);
        AddPage(Texts.Get("Farben"), ShowColors);
        AddPage(Texts.Get("Größen"), ShowSizes);
        AddPage(Texts.Get("Ort"), ShowScenes);
    }

    private void AddParts(string title, MonsterSlot slot) => AddPage(title, () => ShowParts(slot));

    private void AddPage(string title, Action build)
    {
        int index = _pages.Count;
        _pages.Add((EditorParts.Button(_tabs, title, "mb-tab", () => Show(index), "monster-tab"), build));
    }

    private void Show(int page)
    {
        _page = page;
        for (int i = 0; i < _pages.Count; i++)
            _pages[i].Button.EnableInClassList("mb-tab--open", i == page);
        _choices.scrollOffset = Vector2.zero;
        ClearChoices();
        _pages[page].Build();
    }

    private void Roll()
    {
        _look = MonsterMaker.Create(_random);
        ShowMonster();
        // The tiles have the colours of the monster.
        Vector2 place = _choices.scrollOffset;
        Show(_page);
        _choices.scrollOffset = place;
    }

    private void ShowMonster()
    {
        MonsterPainter.DrawInto(_preview, _look, _getScene(_look)?.backdrop, View);
        _picture.MarkDirtyRepaint();
    }

    private void ShowParts(MonsterSlot slot)
    {
        VisualElement list = EditorParts.Box("mb-tiles", _choices);
        if (!MonsterLook.IsNeeded(slot))
        {
            Button none = AddTile(list, _look[slot] == 0, () => Use(slot, 0));
            EditorParts.Text(none, "mb-none", Texts.Get("Ohne"));
        }

        // One after the other, so no frame has too much to draw.
        var waiting = new Queue<(VisualElement Tile, MonsterPart Part)>();
        foreach (MonsterPart part in MonsterParts.Get(slot))
            waiting.Enqueue((AddTile(list, _look[slot] == part.Number, () => Use(slot, part.Number)), part));
        int build = ++_build;
        list.schedule.Execute(() =>
        {
            for (int i = 0; i < 4 && waiting.Count > 0 && build == _build; i++)
            {
                (VisualElement tile, MonsterPart part) = waiting.Dequeue();
                var picture = new RenderTexture(TileSize, TileSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                _tiles.Add(picture);
                MonsterPainter.DrawPart(picture, _look, slot, part, TileColor);
                tile.style.backgroundImage = Background.FromRenderTexture(picture);
            }
        }).Every(0).Until(() => waiting.Count == 0 || build != _build);
    }

    private Button AddTile(VisualElement list, bool isChosen, Action onTap)
    {
        Button tile = null;
        tile = EditorParts.Button(list, string.Empty, "mb-tile", () =>
        {
            foreach (VisualElement other in list.Children())
                other.EnableInClassList(ChosenClass, other == tile);
            onTap();
            ShowMonster();
        }, "monster-tile");
        tile.EnableInClassList(ChosenClass, isChosen);
        return tile;
    }

    private void Use(MonsterSlot slot, int number)
    {
        _look[slot] = number;
        // Most monsters have two arms of a kind. The second page changes only one of them.
        if (slot == MonsterSlot.Arm)
            _look[MonsterSlot.SecondArm] = number;
    }

    private void ShowColors()
    {
        AddColors(Texts.Get("Haut"), MonsterLook.Skins, _look.Skin, index => _look.Skin = index);
        AddColors(Texts.Get("Bauch, Flügel und Stoff"), MonsterLook.Skins, _look.Second, index => _look.Second = index);
        AddColors(Texts.Get("Augen und Leuchten"), MonsterLook.Glows, _look.Glow, index => _look.Glow = index);
    }

    private void AddColors(string title, IReadOnlyList<Color32> colors, int chosen, Action<int> choose)
    {
        EditorParts.Text(_choices, "ed-group", title);
        VisualElement list = EditorParts.Box("mb-tiles", _choices);
        for (int i = 0; i < colors.Count; i++)
        {
            int index = i;
            Button tile = AddTile(list, i == chosen, () => choose(index));
            tile.AddToClassList("mb-tile--color");
            tile.style.backgroundColor = (Color)colors[i];
        }
    }

    private void ShowSizes()
    {
        AddSize(Texts.Get("Kopf"), _look.HeadSize, size => _look.HeadSize = size);
        AddSize(Texts.Get("Arme"), _look.ArmSize, size => _look.ArmSize = size);
        AddSize(Texts.Get("Beine"), _look.LegSize, size => _look.LegSize = size);
    }

    private void AddSize(string title, int size, Action<int> choose)
    {
        VisualElement row = EditorParts.Row(_choices, title);
        var slider = new SliderInt(0, MonsterLook.MostSize) { value = size };
        slider.AddToClassList("ed-slider");
        slider.RegisterValueChangedCallback(change =>
        {
            choose(change.newValue);
            ShowMonster();
        });
        row.Add(slider);
    }

    private void ShowScenes()
    {
        VisualElement list = EditorParts.Box("mb-tiles", _choices);
        for (int i = 0; i < MonsterLook.Scenes.Length; i++)
        {
            int index = i;
            Button tile = AddTile(list, i == _look.Scene, () => _look.Scene = index);
            tile.AddToClassList("mb-tile--scene");
            Texture2D picture = _getScene(new MonsterLook { Scene = i })?.bannerBackdrop;
            if (picture != null)
                tile.style.backgroundImage = new StyleBackground(picture);
        }
    }

    private void ClearChoices()
    {
        _build++;
        _choices.Clear();
        foreach (RenderTexture tile in _tiles)
            Release(tile);
        _tiles.Clear();
    }

    private static void Release(RenderTexture texture)
    {
        texture.Release();
        UnityEngine.Object.Destroy(texture);
    }
}
