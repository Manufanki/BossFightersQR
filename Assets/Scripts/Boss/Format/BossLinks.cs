using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

// What the parts of a boss refer to by name.
public enum BossLink { None, Variable, Form, Part }

// Finds and renames the places that mention a variable, a form or a part. Fields that hold such a
// name are called after it: variable, form or part.
public static class BossLinks
{
    public static BossLink GetLink(object owner, FieldInfo field)
    {
        if (field.FieldType != typeof(string))
            return BossLink.None;
        switch (field.Name)
        {
            case "variable": return BossLink.Variable;
            case "form": case "startForm": return BossLink.Form;
            case "part": return BossLink.Part;
            case "name" when owner is BossEffectValue value: return GetLink(value.mode);
            case "name" when owner is BossValueSource source: return GetLink(source.mode);
            default: return BossLink.None;
        }
    }

    public static BossLink GetLink(BossEffectValue.Mode mode) => mode == BossEffectValue.Mode.Variable ? BossLink.Variable
        : mode == BossEffectValue.Mode.PartHealth ? BossLink.Part : BossLink.None;

    public static IEnumerable<string> GetNames(BossData boss, BossLink link)
    {
        switch (link)
        {
            case BossLink.Variable: return boss.variables.Select(variable => variable.name);
            case BossLink.Form: return boss.forms.Select(form => form.name);
            case BossLink.Part: return boss.parts.Select(part => part.name);
            default: return Enumerable.Empty<string>();
        }
    }

    // A name nothing else of this kind has, e.g. "Variable 2".
    public static string FindFreeName(BossData boss, BossLink link, string name)
    {
        var taken = new HashSet<string>(GetNames(boss, link));
        string free = name;
        for (int number = 2; taken.Contains(free); number++)
            free = $"{name} {number}";
        return free;
    }

    // Where the name is used, in words.
    public static List<string> FindUses(BossData boss, BossLink link, string name)
    {
        var places = new List<string>();
        void Look(string place, object part)
        {
            bool isUsed = false;
            Visit(part, (kind, used) =>
            {
                isUsed |= kind == link && used == name;
                return used;
            });
            if (isUsed)
                places.Add(place);
        }

        foreach (BossTrigger trigger in boss.modularTriggers.Where(trigger => trigger != null))
            Look(Texts.Format($"Reaktion „{trigger.triggerName}“"), trigger);
        foreach (BossWidget widget in boss.widgets.Where(widget => widget != null))
            Look(string.IsNullOrEmpty(widget.title) ? Texts.Get("Eine Anzeige") : Texts.Format($"Anzeige „{widget.title}“"), widget);
        foreach (BossPartData part in boss.parts)
            Look(Texts.Format($"Körperteil „{part.name}“"), part);
        if (link == BossLink.Form && boss.startForm == name)
            places.Add(Texts.Get("Startzustand"));
        return places;
    }

    public static void Rename(BossData boss, BossLink link, string before, string now)
    {
        // An empty name has a meaning of its own.
        if (!string.IsNullOrEmpty(before))
            Visit(boss, (kind, used) => kind == link && used == before ? now : used);
    }

    // Shows every mentioned name to change, which answers with the name it should be. Structs are
    // copies, so the changed one is returned.
    private static object Visit(object part, Func<BossLink, string, string> change)
    {
        foreach (FieldInfo field in BossFormat.GetFields(part.GetType()))
        {
            object value = field.GetValue(part);
            if (value is string name)
            {
                BossLink link = GetLink(part, field);
                if (link != BossLink.None && name.Length > 0)
                    field.SetValue(part, change(link, name));
            }
            else if (value is IList list)
            {
                foreach (object entry in list)
                    if (entry != null && IsPart(entry.GetType()))
                        Visit(entry, change);
            }
            else if (value != null && IsPart(field.FieldType))
                field.SetValue(part, Visit(value, change));
        }
        return part;
    }

    private static bool IsPart(Type type) => !type.IsPrimitive && !type.IsEnum && type != typeof(string);
}
