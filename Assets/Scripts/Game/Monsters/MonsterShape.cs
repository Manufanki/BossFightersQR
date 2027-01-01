using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The triangles of a whole monster or of a single part, put together and coloured. Right is
// positive, down is positive, and a monster stands at height 700 with its middle at 0.
public sealed class MonsterShape
{
    public const int PointSize = 6;
    private const float StepsPerUnit = 32;
    private const float Ground = 700;
    // Glow is thinner than this and does not count for the size of a monster.
    private const byte Solid = 250;

    private const int Behind = 0;
    private const int Middle = 1;
    private const int Front = 2;

    private readonly List<Vector3> _points = new List<Vector3>();
    private readonly List<Color32> _colors = new List<Color32>();
    private readonly List<int> _indices = new List<int>();
    private readonly Color32[] _palette;
    private Vector2 _min = new Vector2(float.MaxValue, float.MaxValue);
    private Vector2 _max = new Vector2(float.MinValue, float.MinValue);

    // Without the glow.
    public Rect Bounds => _points.Count == 0 ? new Rect(-1, -1, 2, 2) : Rect.MinMaxRect(_min.x, _min.y, _max.x, _max.y);

    private MonsterShape(MonsterLook look) => _palette = CreatePalette(look);

    public static MonsterShape CreateMonster(MonsterLook look)
    {
        var shape = new MonsterShape(look);
        shape.AddMonster(look);
        return shape;
    }

    // For choosing: a part alone, in the colours of the monster.
    public static MonsterShape CreatePart(MonsterLook look, MonsterSlot slot, MonsterPart part)
    {
        var shape = new MonsterShape(look);
        if (slot == MonsterSlot.Pattern)
        {
            // A pattern needs something to be on. Bodies of bone have none.
            int body = part.Layers.ContainsKey(look[MonsterSlot.Body]) ? look[MonsterSlot.Body] : MonsterParts.Get(MonsterSlot.Body)[0].Number;
            shape.Add(MonsterParts.Find(MonsterSlot.Body, body), Middle, 0, 0);
            shape.Add(part, body, 0, 0);
            return shape;
        }
        bool isPair = !part.IsSingle && (slot == MonsterSlot.Eyes || slot == MonsterSlot.Leg);
        float distance = slot == MonsterSlot.Eyes ? 42 : 64;
        for (int layer = Behind; layer <= Front; layer++)
        {
            if (isPair)
                shape.AddPair(part, layer, distance, 0, 1);
            else
                shape.Add(part, layer, 0, 0, slot == MonsterSlot.SecondArm ? -1 : 1);
        }
        return shape;
    }

    // The same rules as in Tools/BossArt/monsters/compose.py.
    private void AddMonster(MonsterLook look)
    {
        MonsterPart Find(MonsterSlot slot) => MonsterParts.Find(slot, look[slot]);
        MonsterPart body = Find(MonsterSlot.Body);
        MonsterPart leg = Find(MonsterSlot.Leg);
        MonsterPart head = Find(MonsterSlot.Head);
        (float neck, float shoulderX, float shoulderY, float legX, float backY) = (body.Values[0], body.Values[1], body.Values[2], body.Values[3], body.Values[4]);
        float legSize = MonsterLook.GetScale(look.LegSize);
        float armSize = MonsterLook.GetScale(look.ArmSize);
        float size = MonsterLook.GetScale(look.HeadSize);
        float hip = Ground - leg.Values[0] * legSize;
        float chin = hip + neck + 10;

        Add(Find(MonsterSlot.Back), Middle, 0, hip + backY);
        Add(Find(MonsterSlot.Tail), Middle, 46, hip - 20);
        Add(body, Behind, 0, hip);
        if (leg.IsSingle)
            Add(leg, Middle, 0, hip, legSize);
        else
            AddPair(leg, Middle, legX, hip, legSize);
        Add(Find(MonsterSlot.Arm), Middle, shoulderX - 14, hip + shoulderY, armSize);
        Add(Find(MonsterSlot.SecondArm), Middle, 14 - shoulderX, hip + shoulderY, -armSize);
        Add(body, Middle, 0, hip);
        Add(Find(MonsterSlot.Pattern), body.Number, 0, hip);
        Add(body, Front, 0, hip);

        float[] face = head.Values;
        float Y(float y) => chin + y * size;
        float topSize = size * face[6] / 80;
        MonsterPart top = Find(MonsterSlot.Top);
        Add(top, Behind, 0, Y(face[5]), topSize);
        AddPair(Find(MonsterSlot.Ears), Middle, face[7] * size * 0.92f, Y(face[8]), size);
        Add(head, Behind, 0, chin, size);
        Add(head, Middle, 0, chin, size);
        Add(Find(MonsterSlot.Mouth), Middle, 0, Y(face[3]), size * face[4] * 0.9f);
        MonsterPart eyes = Find(MonsterSlot.Eyes);
        if (eyes != null && eyes.IsSingle)
            Add(eyes, Middle, 0, Y(face[0]), size * face[2] * 0.95f);
        else
            AddPair(eyes, Middle, face[1] * size, Y(face[0]), size * face[2]);
        Add(top, Middle, 0, Y(face[5]), topSize);
    }

    private void AddPair(MonsterPart part, int layer, float x, float y, float scale)
    {
        Add(part, layer, -x, y, -scale);
        Add(part, layer, x, y, scale);
    }

    // A negative scale mirrors the part.
    private void Add(MonsterPart part, int layer, float x, float y, float scale = 1)
    {
        if (part == null || !part.Layers.TryGetValue(layer, out int place))
            return;

        byte[] bytes = MonsterParts.Bytes;
        int start = _points.Count;
        int count = BitConverter.ToUInt16(bytes, place);
        int indices = BitConverter.ToInt32(bytes, place + 2);
        place += 6;
        for (int i = 0; i < count; i++, place += PointSize)
        {
            var point = new Vector2(x + BitConverter.ToInt16(bytes, place) / StepsPerUnit * scale, y + BitConverter.ToInt16(bytes, place + 2) / StepsPerUnit * Mathf.Abs(scale));
            Color32 color = _palette[bytes[place + 4]];
            color.a = bytes[place + 5];
            _points.Add(point);
            _colors.Add(color);
            if (color.a < Solid)
                continue;
            _min = Vector2.Min(_min, point);
            _max = Vector2.Max(_max, point);
        }
        for (int i = 0; i < indices; i++, place += 2)
            _indices.Add(start + BitConverter.ToUInt16(bytes, place));
    }

    public Mesh CreateMesh()
    {
        var mesh = new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
        mesh.SetVertices(_points);
        mesh.SetColors(_colors);
        mesh.SetTriangles(_indices, 0);
        return mesh;
    }

    // Skin, second colour and glow, each with a dark and a light shade, then the fixed colours.
    private static Color32[] CreatePalette(MonsterLook look)
    {
        var colors = new List<Color32>();
        foreach (Color color in new Color[] { MonsterLook.Skins[look.Skin], MonsterLook.Skins[look.Second], MonsterLook.Glows[look.Glow] })
        {
            Color.RGBToHSV(color, out float hue, out float saturation, out float value);
            colors.Add(color);
            colors.Add(Color.HSVToRGB(Mathf.Repeat(hue + 0.015f, 1), Mathf.Min(1, saturation * 1.1f), value * 0.7f));
            colors.Add(Color.Lerp(color, Color.white, 0.3f));
        }
        colors.AddRange(MonsterParts.FixedColors);
        return colors.ToArray();
    }
}
