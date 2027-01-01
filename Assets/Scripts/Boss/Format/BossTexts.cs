using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

// All texts of a boss, including the names its parts use to refer to each other.
public static class BossTexts
{
    // A name is translated the same way everywhere, so the references still fit.
    public static void Translate(BossData boss) => Change(boss, Texts.Get);

    public static IReadOnlyList<string> GetAll(BossData boss)
    {
        var texts = new List<string>();
        Change(boss, text =>
        {
            texts.Add(text);
            return text;
        });
        return texts;
    }

    private static object Change(object value, Func<string, string> change)
    {
        switch (value)
        {
            case null: return null;
            case string text: return string.IsNullOrWhiteSpace(text) ? text : change(text);
            case IList list:
                for (int i = 0; i < list.Count; i++)
                    list[i] = Change(list[i], change);
                return list;
        }
        if (value is Enum || value.GetType().IsPrimitive)
            return value;
        foreach (FieldInfo field in BossFormat.GetFields(value.GetType()))
            field.SetValue(value, Change(field.GetValue(value), change));
        return value;
    }
}
