using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

// The order is part of saved monsters and of the file with the parts.
public enum MonsterSlot { Body, Pattern, Head, Eyes, Mouth, Ears, Top, Arm, Leg, Back, Tail, SecondArm }

// One piece to build monsters from: coloured triangles and the places where others are attached.
public sealed class MonsterPart
{
    public MonsterSlot Slot;
    // Saved monsters remember this number.
    public int Number;
    public string Name;
    // Sits in the middle once, instead of left and right.
    public bool IsSingle;
    public float[] Values;
    // Where its triangles start in the file. For most parts the layers behind (0), in the middle (1)
    // and in front (2), for patterns one for every body.
    public readonly Dictionary<int, int> Layers = new Dictionary<int, int>();
}

// The collection of body parts, drawn by Tools/BossArt/monsters.
public static class MonsterParts
{
    private const int KindCount = 11;

    private static byte[] _bytes;
    private static List<MonsterPart>[] _parts;
    private static Color32[] _fixedColors;

    public static byte[] Bytes { get { Load(); return _bytes; } }
    // Colours that nobody can change, like the white of an eye.
    public static IReadOnlyList<Color32> FixedColors { get { Load(); return _fixedColors; } }

    public static IReadOnlyList<MonsterPart> Get(MonsterSlot slot)
    {
        Load();
        return _parts[(int)(slot == MonsterSlot.SecondArm ? MonsterSlot.Arm : slot)];
    }

    // Null for nothing and for parts a newer version brought.
    public static MonsterPart Find(MonsterSlot slot, int number) => Get(slot).FirstOrDefault(part => part.Number == number);

    public static int GetNumber(MonsterSlot slot, string name) => name.Length == 0 ? 0 : Get(slot).First(part => part.Name == name).Number;

    private static void Load()
    {
        if (_parts != null)
            return;

        _bytes = Resources.Load<TextAsset>("Monsters/parts").bytes;
        List<MonsterPart>[] parts = Enumerable.Range(0, KindCount).Select(_ => new List<MonsterPart>()).ToArray();
        using var stream = new MemoryStream(_bytes);
        using var reader = new BinaryReader(stream);
        if (reader.ReadByte() != 1)
            throw new FormatException("These monster parts belong to another version.");
        _fixedColors = new Color32[reader.ReadByte()];
        for (int i = 0; i < _fixedColors.Length; i++)
            _fixedColors[i] = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), 255);
        for (int left = reader.ReadUInt16(); left > 0; left--)
        {
            var part = new MonsterPart { Slot = (MonsterSlot)reader.ReadByte(), Number = reader.ReadByte() };
            part.Name = Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadByte()));
            part.IsSingle = reader.ReadBoolean();
            part.Values = new float[reader.ReadByte()];
            for (int i = 0; i < part.Values.Length; i++)
                part.Values[i] = reader.ReadSingle();
            for (int layers = reader.ReadByte(); layers > 0; layers--)
            {
                part.Layers[reader.ReadByte()] = (int)stream.Position;
                int points = reader.ReadUInt16();
                int indices = reader.ReadInt32();
                stream.Position += points * MonsterShape.PointSize + indices * 2;
            }
            parts[(int)part.Slot].Add(part);
        }
        _parts = parts;
    }
}
