using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

// Shows how the heroes strike the boss: arrows, the swing of a sword or a rain of magic. A
// Support looks the same with plus signs that move along. Pictures and sizes are in BossFightStyle.uss.
public sealed class AttackView : HudView
{
    // Milliseconds until the first arrow, the blade or the first magic missile hits.
    public const int ArrowFlight = 380;
    public const int SwordImpact = 300;
    public const int MissileFlight = 520;

    private const int ArrowCount = 4;
    private const int MissileCount = 7;
    private const string StruckClass = "fight-picture--struck";

    private sealed class Sprite
    {
        public VisualElement Element;
        public float Start;
        public float Duration;
        // Places the element; gets the milliseconds since its start.
        public Action<VisualElement, float> Pose;
    }

    private readonly VisualElement _root;
    private readonly VisualElement _layer;
    private readonly VisualElement _target;
    private readonly HitClock _clock;
    private readonly List<Sprite> _sprites = new List<Sprite>();
    private readonly List<VisualElement> _pictures;
    private readonly IVisualElementScheduledItem _ticker;

    public AttackView(VisualElement root, GameSession session, HitClock clock) : base(session)
    {
        _root = root;
        _layer = root.Q("attack-layer");
        _target = root.Q("attack-target");
        _pictures = root.Query(className: "fight-picture").ToList();
        _clock = clock;
        _ticker = _layer.schedule.Execute(Tick).Every(15);
        _ticker.Pause();
        Bind(() => session.Boss.OnHitIncoming += Play, () => session.Boss.OnHitIncoming -= Play);
        Bind(() => { }, Clear);
    }

    // Poison and losses of life have no animation.
    private void Play(DamageType type, DamageSource source)
    {
        if (!type.IsAttack())
            return;

        Vector2 target = _layer.WorldToLocal(_target.worldBound.center);
        VisualElement hero = _root.Q(className: "hero--active");
        Vector2 from = hero != null ? _layer.WorldToLocal(hero.worldBound.center) : new Vector2(target.x, _layer.layout.height);
        // Without a layout there is nothing to see.
        if (float.IsNaN(target.x + target.y + from.x + from.y))
            return;

        bool isSupport = source == DamageSource.Support;
        switch (type)
        {
            case DamageType.Ranged:
                ShootArrows(from, target, isSupport);
                Strike(ArrowFlight);
                break;
            case DamageType.Magic:
                CastMissiles(from, target, isSupport);
                Strike(MissileFlight);
                break;
            default:
                SwingSword(target, isSupport);
                Strike(SwordImpact);
                break;
        }
        _ticker.Resume();
    }

    private void Strike(int delay)
    {
        _clock.Expect(delay);
        foreach (VisualElement picture in _pictures)
        {
            picture.schedule.Execute(() => picture.AddToClassList(StruckClass)).StartingIn(delay);
            picture.schedule.Execute(() => picture.RemoveFromClassList(StruckClass)).StartingIn(delay + 110);
        }
    }

    // The arrows get stuck in the boss for a moment.
    private void ShootArrows(Vector2 from, Vector2 target, bool isSupport)
    {
        for (int i = 0; i < ArrowCount; i++)
        {
            Vector2 end = target + Scatter(i, ArrowCount, 58);
            // A flat curve, so that the tip still points to the boss at the end.
            Vector2 bend = (from + end) / 2 + new Vector2(0, -30);
            Add("attack-arrow", i * 85, ArrowFlight + 650, (arrow, time) =>
            {
                float t = Mathf.Min(1, time / ArrowFlight);
                Move(arrow, Curve(from, bend, end, t));
                Turn(arrow, CurveDirection(from, bend, end, t));
                arrow.style.opacity = 1 - Mathf.Clamp01((time - ArrowFlight - 350) / 300);
            });
            if (isSupport)
            {
                float side = i % 2 == 0 ? 24 : -24;
                AddPlus(i * 85, ArrowFlight + 650, time => Beside(from, bend, end, Mathf.Min(1, time / ArrowFlight), side), ArrowFlight + 350);
            }
            AddBurst("attack-burst--ranged", end, i * 85 + ArrowFlight, 0.6f);
        }
    }

    // The missiles fan out and come down on the boss from all sides.
    private void CastMissiles(Vector2 from, Vector2 target, bool isSupport)
    {
        for (int i = 0; i < MissileCount; i++)
        {
            Vector2 end = target + Scatter(i, MissileCount, 72);
            float side = i % 2 == 0 ? -1 : 1;
            Vector2 bend = new Vector2(target.x + side * Random.Range(130f, 260f), target.y - Random.Range(120f, 240f));
            Add("attack-missile", i * 75, MissileFlight, (missile, time) =>
            {
                float t = GetMissileProgress(time);
                Move(missile, Curve(from, bend, end, t));
                Turn(missile, CurveDirection(from, bend, end, t));
            });
            if (isSupport)
                AddPlus(i * 75, MissileFlight + 180, time => Beside(from, bend, end, GetMissileProgress(time), side * 26), MissileFlight);
            AddBurst("attack-burst--magic", end, i * 75 + MissileFlight, 0.9f);
        }
    }

    // Slow at first, then faster and faster.
    private static float GetMissileProgress(float time)
    {
        float t = Mathf.Min(1, time / MissileFlight);
        return t * t * (1.6f - 0.6f * t);
    }

    // The blade turns around its handle, which is below the target. The trail shares that point.
    private void SwingSword(Vector2 target, bool isSupport)
    {
        const float Lift = 160, SwingStart = 160, SwingEnd = 380;
        Vector2 handle = target + new Vector2(20, 150);
        // In degrees, 0 is upright.
        float GetAngle(float time) => 45 + 25 * Mathf.Clamp01(time / Lift)
            - 150 * Mathf.SmoothStep(0, 1, (time - SwingStart) / (SwingEnd - SwingStart));
        Add("attack-slash", SwingStart + 40, 480, (slash, time) =>
        {
            Move(slash, handle);
            slash.style.opacity = Mathf.Min(1, time / 90) * (1 - Mathf.Clamp01((time - 180) / 300));
        });
        Add("attack-sword", 0, SwingEnd + 260, (sword, time) =>
        {
            Move(sword, handle);
            sword.style.rotate = new Rotate(Angle.Degrees(GetAngle(time)));
            sword.style.opacity = Mathf.Min(1, time / 100) * (1 - Mathf.Clamp01((time - SwingEnd - 60) / 200));
        });
        for (int i = 0; isSupport && i < 4; i++)
        {
            // Along the blade, in turns before and behind it.
            float distance = 62 + 38 * i, side = i % 2 == 0 ? 26 : -26;
            AddPlus(0, SwingEnd + 260, time =>
            {
                float angle = GetAngle(time) * Mathf.Deg2Rad;
                var blade = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
                return handle + blade * distance + new Vector2(-blade.y, blade.x) * side;
            }, SwingEnd + 60);
        }
        AddBurst("attack-burst--melee", target, SwordImpact, 1.4f);
    }

    // A plus sign that follows an arrow, a missile or the blade.
    private void AddPlus(float delay, float duration, Func<float, Vector2> getPosition, float fadeStart)
    {
        Add("attack-plus", delay, duration, (plus, time) =>
        {
            Move(plus, getPosition(time));
            Resize(plus, Mathf.Lerp(0.4f, 1, time / 120));
            plus.style.opacity = 1 - Mathf.Clamp01((time - fadeStart) / (duration - fadeStart));
        });
    }

    // Beside the flight path, a little behind the tip.
    private static Vector2 Beside(Vector2 from, Vector2 bend, Vector2 to, float t, float side)
    {
        Vector2 direction = CurveDirection(from, bend, to, t).normalized;
        return Curve(from, bend, to, t) - direction * 12 + new Vector2(-direction.y, direction.x) * side;
    }

    private void AddBurst(string ussClass, Vector2 position, float delay, float size)
    {
        VisualElement burst = Add("attack-burst", delay, 280, (element, time) =>
        {
            float t = time / 280;
            Move(element, position);
            Resize(element, size * Mathf.Lerp(0.3f, 1, Mathf.Sqrt(t)));
            element.style.opacity = 1 - t * t;
        });
        burst.AddToClassList(ussClass);
    }

    private VisualElement Add(string ussClass, float delay, float duration, Action<VisualElement, float> pose)
    {
        var element = new VisualElement { pickingMode = PickingMode.Ignore };
        element.AddToClassList("attack-sprite");
        element.AddToClassList(ussClass);
        element.style.visibility = Visibility.Hidden;
        _layer.Add(element);
        _sprites.Add(new Sprite { Element = element, Start = Now + delay, Duration = duration, Pose = pose });
        return element;
    }

    private void Tick()
    {
        for (int i = _sprites.Count - 1; i >= 0; i--)
        {
            Sprite sprite = _sprites[i];
            float time = Now - sprite.Start;
            if (time < 0)
                continue;
            if (time >= sprite.Duration)
            {
                sprite.Element.RemoveFromHierarchy();
                _sprites.RemoveAt(i);
                continue;
            }
            sprite.Element.style.visibility = Visibility.Visible;
            sprite.Pose(sprite.Element, time);
        }
        if (_sprites.Count == 0)
            _ticker.Pause();
    }

    private void Clear()
    {
        _ticker.Pause();
        foreach (Sprite sprite in _sprites)
            sprite.Element.RemoveFromHierarchy();
        _sprites.Clear();
        foreach (VisualElement picture in _pictures)
            picture.RemoveFromClassList(StruckClass);
    }

    private static float Now => Time.realtimeSinceStartup * 1000;

    // Points spread evenly around the middle, each a little off.
    private static Vector2 Scatter(int index, int count, float radius)
    {
        float angle = (index * 0.618f + Random.Range(-0.05f, 0.05f)) * Mathf.PI * 2;
        float distance = radius * Mathf.Sqrt((index + 0.6f) / count);
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
    }

    private static Vector2 Curve(Vector2 from, Vector2 bend, Vector2 to, float t) =>
        Vector2.LerpUnclamped(Vector2.LerpUnclamped(from, bend, t), Vector2.LerpUnclamped(bend, to, t), t);

    private static Vector2 CurveDirection(Vector2 from, Vector2 bend, Vector2 to, float t) =>
        Vector2.LerpUnclamped(bend - from, to - bend, t);

    private static void Move(VisualElement element, Vector2 position) =>
        element.style.translate = new Translate(position.x, position.y);

    // The pictures point to the right.
    private static void Turn(VisualElement element, Vector2 direction) =>
        element.style.rotate = new Rotate(Angle.Degrees(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));

    private static void Resize(VisualElement element, float size) =>
        element.style.scale = new Scale(new Vector2(size, size));
}
