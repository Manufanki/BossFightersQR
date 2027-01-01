using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Two cannons in the lower corners shoot confetti over the whole screen. All pieces are one mesh,
// so that phones can draw them easily.
public sealed class ConfettiView : UiView
{
    private const string ReadyClass = "confetti-cannon--ready";
    private const string FiringClass = "confetti-cannon--firing";
    private const int PiecesPerShot = 60;
    private const float Lifetime = 6;

    // Where the cannons stand, as a part of the width and in units above the lower edge.
    private const float MuzzleX = 0.17f;
    private const float MuzzleHeight = 120;

    private static readonly Color32[] Colors =
    {
        new Color32(255, 92, 120, 255), new Color32(255, 205, 80, 255), new Color32(94, 208, 112, 255),
        new Color32(96, 180, 255, 255), new Color32(190, 120, 255, 255), new Color32(255, 255, 255, 255)
    };

    private struct Piece
    {
        public Vector2 Start;
        public Vector2 Speed;
        public Vector2 Size;
        public Color32 Color;
        public float Time;
        public float Phase;
        public float Spin;
    }

    private readonly VisualElement _layer;
    private readonly VisualElement[] _cannons;
    private readonly List<Piece> _pieces = new List<Piece>();
    private readonly List<IVisualElementScheduledItem> _steps = new List<IVisualElementScheduledItem>();
    private readonly IVisualElementScheduledItem _ticker;

    public bool IsFlying => _pieces.Count > 0;

    public ConfettiView(VisualElement root)
    {
        _layer = root.Q("confetti");
        _cannons = new[] { root.Q("confetti-cannon-left"), root.Q("confetti-cannon-right") };
        Bind(() => _layer.generateVisualContent += Draw, () => _layer.generateVisualContent -= Draw);
        _ticker = _layer.schedule.Execute(Tick).Every(15);
        _ticker.Pause();
        Bind(() => { }, Clear);
    }

    // The cannons roll in, fire three times and leave.
    public void Play()
    {
        Clear();
        SetCannons(ReadyClass, true);
        for (int shot = 0; shot < 3; shot++)
        {
            int start = 450 + shot * 650;
            After(start, () =>
            {
                SetCannons(FiringClass, true);
                Fire();
            });
            After(start + 120, () => SetCannons(FiringClass, false));
        }
        After(2600, () => SetCannons(ReadyClass, false));
    }

    private void After(int delay, System.Action action) => _steps.Add(_layer.schedule.Execute(action).StartingIn(delay));

    private void SetCannons(string ussClass, bool isOn)
    {
        foreach (VisualElement cannon in _cannons)
            cannon.EnableInClassList(ussClass, isOn);
    }

    private void Fire()
    {
        float width = _layer.layout.width, height = _layer.layout.height;
        if (float.IsNaN(width + height) || width <= 0)
            return;

        for (int i = 0; i < PiecesPerShot * 2; i++)
        {
            bool isLeft = i % 2 == 0;
            _pieces.Add(new Piece
            {
                Start = new Vector2(width * (isLeft ? MuzzleX : 1 - MuzzleX), height - MuzzleHeight),
                Speed = new Vector2((isLeft ? 1 : -1) * Random.Range(-0.1f, 1.3f) * width, -Random.Range(0.9f, 2.1f) * height),
                Size = new Vector2(Random.Range(5f, 8f), Random.Range(8f, 14f)),
                Color = Colors[Random.Range(0, Colors.Length)],
                Time = Now,
                Phase = Random.Range(0, Mathf.PI * 2),
                Spin = Random.Range(3f, 9f) * (Random.value < 0.5f ? -1 : 1)
            });
        }
        _ticker.Resume();
    }

    // The air stops the pieces quickly, then they sink slowly and swing from side to side.
    private static Vector2 GetPosition(Piece piece, float time, float height)
    {
        const float Drag = 1.7f;
        float fall = 0.3f * height;
        float glide = (1 - Mathf.Exp(-Drag * time)) / Drag;
        return piece.Start + new Vector2(
            piece.Speed.x * glide + Mathf.Sin(piece.Phase + time * 3) * 10 * Mathf.Min(1, time),
            (piece.Speed.y - fall) * glide + fall * time);
    }

    private void Tick()
    {
        float height = _layer.layout.height;
        _pieces.RemoveAll(piece => Now - piece.Time > Lifetime || GetPosition(piece, Now - piece.Time, height).y > height + 20);
        _layer.MarkDirtyRepaint();
        if (_pieces.Count == 0)
            _ticker.Pause();
    }

    private void Draw(MeshGenerationContext context)
    {
        if (_pieces.Count == 0)
            return;

        MeshWriteData mesh = context.Allocate(_pieces.Count * 4, _pieces.Count * 6);
        float height = _layer.layout.height;
        for (int i = 0; i < _pieces.Count; i++)
        {
            Piece piece = _pieces[i];
            float time = Now - piece.Time;
            Vector2 center = GetPosition(piece, time, height);
            float angle = piece.Phase + piece.Spin * time * 0.5f;
            // Seen from the side while it turns over; never negative, or the back would be invisible.
            float flip = 0.2f + 0.8f * Mathf.Abs(Mathf.Cos(piece.Phase + piece.Spin * time));
            var right = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (piece.Size.x / 2);
            var down = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle)) * (piece.Size.y / 2 * flip);
            AddVertex(mesh, center - right - down, piece.Color);
            AddVertex(mesh, center + right - down, piece.Color);
            AddVertex(mesh, center + right + down, piece.Color);
            AddVertex(mesh, center - right + down, piece.Color);
        }
        for (int i = 0; i < _pieces.Count; i++)
            foreach (int corner in new[] { 0, 1, 2, 2, 3, 0 })
                mesh.SetNextIndex((ushort)(i * 4 + corner));
    }

    private static void AddVertex(MeshWriteData mesh, Vector2 position, Color32 color) =>
        mesh.SetNextVertex(new Vertex { position = new Vector3(position.x, position.y, Vertex.nearZ), tint = color });

    private void Clear()
    {
        _ticker.Pause();
        foreach (IVisualElementScheduledItem step in _steps)
            step.Pause();
        _steps.Clear();
        _pieces.Clear();
        SetCannons(ReadyClass, false);
        SetCannons(FiringClass, false);
        _layer.MarkDirtyRepaint();
    }

    private static float Now => Time.realtimeSinceStartup;
}
