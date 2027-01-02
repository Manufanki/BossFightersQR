using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Draws a card large and sharp on a panel of its own, which nobody sees, and makes a PDF of it.
[RequireComponent(typeof(PanelRenderer))]
public sealed class CardPrinter : MonoBehaviour
{
    // About 500 dots per inch.
    private const int Width = 1260;
    private const int Height = 1760;
    // The width of "card--large" in CardStyle.uss.
    private const float LayoutWidth = 320;
    private const int FramesToDraw = 4;
    private const float SmallestText = 8;
    private const int Quality = 95;
    // A file with the whole game would be too large for phones.
    private const int QualityForMany = 82;
    private const int Many = 24;

    private PanelRenderer _renderer;
    private RenderTexture _texture;
    private VisualElement _root;
    // One after the other on the same panel.
    private readonly Queue<CardData> _waiting = new Queue<CardData>();
    private readonly List<CardPdf.Picture> _fronts = new List<CardPdf.Picture>();
    private readonly List<string> _codes = new List<string>();
    private Func<CardData, Texture2D> _createPicture;
    private Action<int> _onProgress;
    private bool _isSheet;
    private int _quality;
    private CardData _card;

    public bool IsPrinting => _card != null;

    private Texture2D _picture;
    private Action<byte[]> _onDone;
    private Label _text;
    private int _framesLeft;

    public static CardPrinter Create(PanelSettings settings)
    {
        // Inactive, so nothing is drawn before somebody prints.
        var owner = new GameObject("Card Printer");
        owner.SetActive(false);
        PanelSettings own = Instantiate(settings);
        own.scaleMode = PanelScaleMode.ConstantPixelSize;
        own.scale = Width / LayoutWidth;
        // An unseen layer over the whole menu. Without this it would swallow every tap.
        own.SetScreenToPanelSpaceFunction(_ => new Vector2(float.NaN, float.NaN));
        var renderer = owner.AddComponent<PanelRenderer>();
        renderer.panelSettings = own;
        renderer.visualTreeAsset = Resources.Load<VisualTreeAsset>("Print/CardPrint");
        return owner.AddComponent<CardPrinter>();
    }

    private void Awake()
    {
        _renderer = GetComponent<PanelRenderer>();
        _renderer.RegisterUIReloadCallback(HandleUIReload);
    }

    private void OnDestroy()
    {
        if (_renderer != null)
        {
            _renderer.UnregisterUIReloadCallback(HandleUIReload);
            Destroy(_renderer.panelSettings);
        }
        Clean();
    }

    private void HandleUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
    {
        _root = root;
        _text = null;
    }

    // Takes a few frames. A second request while one is running replaces it. Every card needs its
    // picture; createPicture may add a sharper one or answer with null.
    public void Print(CardData card, Func<CardData, Texture2D> createPicture, Action<byte[]> onDone) => Print(new[] { card }, createPicture, false, null, onDone);

    // All cards on as few sheets as possible. Progress is the number of finished cards.
    public void PrintSheets(IReadOnlyList<CardData> cards, Func<CardData, Texture2D> createPicture, Action<int> onProgress, Action<byte[]> onDone) => Print(cards, createPicture, true, onProgress, onDone);

    private void Print(IReadOnlyList<CardData> cards, Func<CardData, Texture2D> createPicture, bool isSheet, Action<int> onProgress, Action<byte[]> onDone)
    {
        Clean();
        foreach (CardData card in cards)
            _waiting.Enqueue(card);
        _createPicture = createPicture;
        _onProgress = onProgress;
        _quality = cards.Count > Many ? QualityForMany : Quality;
        _isSheet = isSheet;
        _onDone = onDone;
        _texture = new RenderTexture(Width, Height, 24);
        GetComponent<PanelRenderer>().panelSettings.targetTexture = _texture;
        TakeNext();
        gameObject.SetActive(true);
    }

    private void TakeNext()
    {
        if (_picture != null)
            Destroy(_picture);
        _card = _waiting.Dequeue();
        _picture = _createPicture(_card);
        _text = null;
    }

    private void Update()
    {
        if (_card == null || _root == null)
            return;
        if (_text == null)
        {
            ShowCard();
            return;
        }
        if (!HasRoom())
        {
            _text.style.fontSize = _text.resolvedStyle.fontSize - 1;
            _framesLeft = FramesToDraw;
            return;
        }
        if (--_framesLeft > 0)
            return;

        _fronts.Add(new CardPdf.Picture { Jpeg = ReadTexture(), Width = Width, Height = Height });
        _codes.Add(_card.qrId);
        _onProgress?.Invoke(_fronts.Count);
        if (_waiting.Count > 0)
        {
            TakeNext();
            return;
        }

        var file = Resources.Load<TextAsset>("Print/card-back");
        var back = new CardPdf.Picture { Jpeg = file.bytes, Width = Width, Height = Height };
        byte[] pdf = _isSheet ? CardPdf.WriteSheets(_fronts, _codes, back) : CardPdf.Write(_fronts[0], back, _codes[0]);
        Resources.UnloadAsset(file);
        Action<byte[]> onDone = _onDone;
        Clean();
        gameObject.SetActive(false);
        onDone(pdf);
    }

    private void ShowCard()
    {
        _root.Clear();
        var view = new CardView(_card, null, "card--large");
        view.AddToClassList("card--print");
        if (_picture != null)
            view.Q(className: "card-picture").style.backgroundImage = new StyleBackground(_picture);
        _root.Add(view);
        _text = view.Q<Label>(className: "card-text");
        _framesLeft = FramesToDraw;
    }

    // On paper nothing of a long text may be missing.
    private bool HasRoom()
    {
        Rect room = _text.contentRect;
        if (float.IsNaN(room.height) || room.height <= 0 || _text.resolvedStyle.fontSize <= SmallestText)
            return true;
        return _text.MeasureTextSize(_text.text, room.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined).y <= room.height;
    }

    private byte[] ReadTexture()
    {
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = _texture;
        var copy = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        copy.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        RenderTexture.active = before;
        byte[] jpeg = copy.EncodeToJPG(_quality);
        Destroy(copy);
        return jpeg;
    }

    private void Clean()
    {
        _root?.Clear();
        _waiting.Clear();
        _fronts.Clear();
        _codes.Clear();
        _createPicture = null;
        _onProgress = null;
        _text = null;
        _card = null;
        _onDone = null;
        if (_picture != null)
            Destroy(_picture);
        if (_texture != null)
            Destroy(_texture);
        _picture = null;
        _texture = null;
    }
}
