using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Which parts and colours a monster is made of. As text it is so short that it is saved, copied and
// uploaded instead of a picture.
public sealed class MonsterLook
{
    public const int SlotCount = 12;
    public const int MostSize = 16;
    private const int NormalSize = 6;
    // Also keeps monsters apart from the names of bosses.
    private const string Start = "M1";
    private const string Digits = "0123456789abcdefghijklmnopqrstuvwxyz";

    // Saved monsters remember the position, so new colours and places belong at the end.
    public static readonly Color32[] Skins = Colors("6bb35a 2f8ea0 7d55c7 d9573f e08a3c e3bd4d 4a6fd0 8a5a44 7c8698 c95a96 3fa98a 9c3f5c 4b4a63 b9c46a d8cfc0 5fc3e0 3f6b45 b03a3a 2f3f6b a98ad9");
    public static readonly Color32[] Glows = Colors("ffcf3d f2603c 5fe0e8 b9ec4b ff6ad0 b07bff 4f8dff ff3d3d f6f2e6 3fe08a");
    // The bosses whose landscape a monster can stand in, by asset name.
    public static readonly string[] Scenes =
    {
        "00 Mr Puppet", "01 Der Prinz", "02 Die Seelenjägerin", "03 Der Ätherdrache", "04 Der Steinriese", "05 Der dreiköpfige Oger", "06 Tentakoloss", "07 Magmaros", "08 Bombossa", "09 Jelly", "10 Madame Voodoo"
    };

    // The same places for the players.
    [TextSource] private static readonly string[] SceneNames =
    {
        "Wiese", "Sumpf", "Ruinen", "Dorf am Abend", "Berge", "Bergwald", "Meer", "Vulkan", "Stollen", "Keller", "Hexenwald"
    };

    public static string GetSceneName(string scene) => System.Array.IndexOf(Scenes, scene) is int index && index >= 0 ? Texts.Get(SceneNames[index]) : string.Empty;

    private readonly int[] _parts = new int[SlotCount];

    public int Skin;
    public int Second = 5;
    public int Glow;
    public int Scene;
    public int HeadSize = NormalSize + 3;
    public int ArmSize = NormalSize;
    public int LegSize = NormalSize;

    // The number of the part, or 0 for none.
    public int this[MonsterSlot slot]
    {
        get => _parts[(int)slot];
        set => _parts[(int)slot] = value;
    }

    // A monster without these would fall apart.
    public static bool IsNeeded(MonsterSlot slot) => slot == MonsterSlot.Body || slot == MonsterSlot.Head || slot == MonsterSlot.Leg;

    public static float GetScale(int size) => 0.7f + 0.05f * size;

    public string Write()
    {
        var text = new System.Text.StringBuilder(Start);
        foreach (int part in _parts)
            text.Append(Digits[part / Digits.Length]).Append(Digits[part % Digits.Length]);
        foreach (int value in new[] { Skin, Second, Glow, Scene, HeadSize, ArmSize, LegSize })
            text.Append(Digits[value]);
        return text.ToString();
    }

    // Null if this is no monster. What this version does not know is left out or replaced.
    public static MonsterLook Read(string text)
    {
        if (string.IsNullOrEmpty(text) || text.Length != Start.Length + 2 * SlotCount + 7 || !text.StartsWith(Start, StringComparison.Ordinal))
            return null;
        int[] digits = text.Skip(Start.Length).Select(letter => Digits.IndexOf(letter)).ToArray();
        if (digits.Contains(-1))
            return null;

        var look = new MonsterLook();
        for (int i = 0; i < SlotCount; i++)
        {
            var slot = (MonsterSlot)i;
            int number = digits[2 * i] * Digits.Length + digits[2 * i + 1];
            if (MonsterParts.Find(slot, number) == null)
                number = IsNeeded(slot) ? MonsterParts.Get(slot)[0].Number : 0;
            look[slot] = number;
        }
        int Next(int place, int count) => Math.Min(digits[2 * SlotCount + place], count - 1);
        look.Skin = Next(0, Skins.Length);
        look.Second = Next(1, Skins.Length);
        look.Glow = Next(2, Glows.Length);
        look.Scene = Next(3, Scenes.Length);
        look.HeadSize = Next(4, MostSize + 1);
        look.ArmSize = Next(5, MostSize + 1);
        look.LegSize = Next(6, MostSize + 1);
        return look;
    }

    public MonsterLook Copy() => Read(Write());

    private static Color32[] Colors(string text) => text.Split(' ').Select(hex =>
    {
        int value = Convert.ToInt32(hex, 16);
        return new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);
    }).ToArray();
}
