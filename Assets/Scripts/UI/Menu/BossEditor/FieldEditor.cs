using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;

// Something with fields to edit. Structs are copies, so they need to be written back.
public sealed class FieldTarget
{
    public readonly object Owner;
    public readonly Action WriteBack;
    // After a change that shows or hides other fields.
    public readonly Action Refresh;

    public FieldTarget(object owner, Action refresh, Action writeBack = null)
    {
        Owner = owner;
        Refresh = refresh;
        WriteBack = writeBack;
    }

    public FieldInfo Find(string field) => BossFormat.GetFields(Owner.GetType()).First(found => found.Name == field);
}

// Turns the fields of a boss into inputs. The type of the field decides which one; names and
// explanations come from BossWords, so a new field needs no code here.
public sealed class FieldEditor
{
    // Numbers below zero make no sense anywhere else.
    private static readonly HashSet<string> MayBeNegative = new HashSet<string>
    {
        "attackBonus", "growthPerRound", "bonus", "perDifficulty", "constant", "start", "min", "reaches", "BossVariableData.max"
    };
    private const int MostNumber = 999;
    private const int MostCardNumber = 50;

    private readonly EditorDraft _draft;
    private readonly EditorSheet _sheet;

    // Null for cards.
    public BossData Boss { get; }

    public FieldEditor(EditorDraft draft, EditorSheet sheet, BossData boss = null)
    {
        _draft = draft;
        Boss = boss;
        _sheet = sheet;
    }

    private void Set(FieldTarget target, FieldInfo field, object value)
    {
        field.SetValue(target.Owner, value);
        target.WriteBack?.Invoke();
        _draft.Touch();
    }

    public void AddRows(VisualElement parent, FieldTarget target, params string[] fields)
    {
        foreach (string field in fields)
            if (BossWords.IsUsed(target.Owner, field))
                AddRow(parent, target, target.Find(field));
    }

    public void AddRow(VisualElement parent, FieldTarget target, FieldInfo field, string caption = null)
    {
        object owner = target.Owner;
        object value = field.GetValue(owner);
        caption ??= GetCaption(owner, field);
        if (BossLinks.GetLink(owner, field) != BossLink.None || value is BossEffectValue || value is EffectValue)
        {
            EditorParts.Choice(parent, caption, BossWords.Describe(owner, field, Boss), () => Open(target, field));
            return;
        }

        switch (value)
        {
            case bool truth:
                (string no, string yes) = BossWords.GetAnswers(field);
                EditorParts.Options(parent, caption, new[] { no, yes }, truth ? 1 : 0, chosen =>
                {
                    Set(target, field, chosen == 1);
                    target.Refresh();
                });
                break;
            case int number:
                (int min, int max) = GetRange(field);
                EditorParts.Number(parent, caption, number, min, max, true, changed => Set(target, field, (int)changed));
                break;
            case float number when GetYesNo(owner, field) is BossVariableData variable:
                AddYesNo(parent, caption, variable, number, chosen => Set(target, field, chosen));
                break;
            case float number:
                EditorParts.Number(parent, caption, BossNumber.From(number), MayBeNegative.Contains(field.Name) ? -MostNumber : 0, MostNumber, IsWhole(owner), changed => Set(target, field, (float)changed));
                break;
            case IList list when field.FieldType.GetGenericArguments()[0].IsEnum:
                AddChecks(parent, caption, target, list, field.FieldType.GetGenericArguments()[0]);
                break;
            case Enum _:
                EditorParts.Choice(parent, caption, BossWords.Describe(owner, field, Boss), () => Open(target, field));
                break;
            default:
                AddText(parent, caption, target, field);
                break;
        }
    }

    // In a sentence most fields need no name of their own.
    private static string GetCaption(object owner, FieldInfo field) =>
        BossWords.HasLabel(field) ? BossWords.GetLabel(field) : BossBlocks.Of(owner)?.Name ?? field.Name;

    private void AddText(VisualElement parent, string caption, FieldTarget target, FieldInfo field)
    {
        bool isLong = field.GetCustomAttribute<TextAreaAttribute>() != null;
        VisualElement row = EditorParts.Row(parent, caption);
        row.EnableInClassList("ed-row--long", isLong);
        EditorParts.Input(row, (string)field.GetValue(target.Owner), isLong, text => Set(target, field, text));
    }

    // Any number of the choices.
    private void AddChecks(VisualElement parent, string caption, FieldTarget target, IList list, Type type)
    {
        VisualElement row = EditorParts.Row(parent, caption);
        row.AddToClassList("ed-row--long");
        VisualElement checks = EditorParts.Box("ed-checks", row);
        foreach (Enum choice in Enum.GetValues(type).Cast<Enum>().Where(choice => Convert.ToInt32(choice) != 0 && BossWords.HasName(choice)))
        {
            Button button = null;
            button = EditorParts.Button(checks, BossWords.GetName(choice), "ed-check", () =>
            {
                if (list.Contains(choice))
                    list.Remove(choice);
                else
                    list.Add(choice);
                button.EnableInClassList("ed-check--chosen", list.Contains(choice));
                target.WriteBack?.Invoke();
                _draft.Touch();
            });
            button.EnableInClassList("ed-check--chosen", list.Contains(choice));
        }
    }

    // Opens the window for one field, e.g. after a tap on it in a sentence.
    public void Open(FieldTarget target, FieldInfo field)
    {
        object owner = target.Owner;
        string title = GetCaption(owner, field);
        BossLink link = BossLinks.GetLink(owner, field);
        if (link != BossLink.None)
        {
            PickName(title, link, (string)field.GetValue(owner), BossWords.GetEmpty(field), name =>
            {
                Set(target, field, name);
                target.Refresh();
            });
            return;
        }

        switch (field.GetValue(owner))
        {
            case BossEffectValue _:
                OpenValue(target, field, title);
                break;
            case EffectValue _:
                OpenCardValue(target, field, title);
                break;
            case Enum current:
                PickEnum(title, current, field.FieldType, GetAllowed(owner, field), choice =>
                {
                    Set(target, field, choice);
                    target.Refresh();
                });
                break;
            case bool truth:
                Set(target, field, !truth);
                target.Refresh();
                break;
            default:
                _sheet.Open(title, content => AddRow(content, target, field), target.Refresh);
                break;
        }
    }

    // Some choices only make sense for some fields.
    private static Func<Enum, bool> GetAllowed(object owner, FieldInfo field)
    {
        if (owner is CardEffect)
            return choice => CardBlocks.IsAllowed(owner, choice);
        if (field.FieldType == typeof(StatusEffectType) && !(owner is BossAttack))
            return choice => !Equals(choice, StatusEffectType.None);
        if (field.FieldType == typeof(DamageType))
            return choice => !Equals(choice, DamageType.Poison) || owner is BossFormData;
        if (owner is BossWidget widget && field.Name == "slot")
            return choice => widget.Slots.Contains((BossWidgetSlot)choice);
        return choice => true;
    }

    public void PickEnum(string title, Enum current, Type type, Func<Enum, bool> isAllowed, Action<Enum> onChosen)
    {
        IEnumerable<Enum> choices = Enum.GetValues(type).Cast<Enum>();
        if (type == typeof(BossSecret))
            choices = choices.Append(BossSecret.AttackEffects | BossSecret.Health).Distinct();
        _sheet.Pick(title, choices.Where(choice => BossWords.HasName(choice) && isAllowed(choice)).Select(choice => new EditorChoice
        {
            Text = type == typeof(StatusEffectType) && Convert.ToInt32(choice) == 0 ? Texts.Get("keiner") : BossWords.GetName(choice),
            IsChosen = Equals(choice, current),
            OnChosen = () => onChosen(choice)
        }).ToList());
    }

    // The names the boss already has, and a new one.
    public void PickName(string title, BossLink link, string current, string empty, Action<string> onChosen)
    {
        var choices = new List<EditorChoice>();
        if (empty != null)
            choices.Add(new EditorChoice { Text = empty, IsChosen = string.IsNullOrEmpty(current), OnChosen = () => onChosen(string.Empty) });
        choices.AddRange(BossLinks.GetNames(Boss, link).Select(name => new EditorChoice
        {
            Text = name,
            Detail = link == BossLink.Variable ? BossWords.GetName(Boss.FindVariable(name).type) : null,
            IsChosen = name == current,
            OnChosen = () => onChosen(name)
        }));
        (string text, string free) = link == BossLink.Variable ? (Texts.Get("Neue Variable"), Texts.Get("Variable")) : link == BossLink.Form ? (Texts.Get("Neuer Zustand"), Texts.Get("Zustand")) : (Texts.Get("Neuer Körperteil"), Texts.Get("Körperteil"));
        choices.Add(new EditorChoice { Text = $"+ {text}", OnChosen = () => OpenNew(link, text, free, onChosen) });
        _sheet.Pick(title, choices);
    }

    private void OpenNew(BossLink link, string title, string name, Action<string> onCreated)
    {
        string wanted = BossLinks.FindFreeName(Boss, link, name);
        BossVariableType type = BossVariableType.Whole;
        _sheet.Open(title, content =>
        {
            EditorParts.Input(EditorParts.Row(content, Texts.Get("Name")), wanted, false, text => wanted = text);
            if (link == BossLink.Variable)
                EditorParts.Options(content, Texts.Get("Art"), Enum.GetValues(typeof(BossVariableType)).Cast<Enum>().Select(BossWords.GetName).ToArray(), (int)type, chosen => type = (BossVariableType)chosen);
            EditorParts.Text(content, "ed-hint", Texts.Get("Alles Weitere stellst du im Reiter Kampf ein."));
            EditorParts.Button(content, Texts.Get("Anlegen"), "ed-wide-button", () =>
            {
                string created = BossLinks.FindFreeName(Boss, link, string.IsNullOrWhiteSpace(wanted) ? name : wanted.Trim());
                if (link == BossLink.Variable)
                    Boss.variables.Add(new BossVariableData { name = created, type = type });
                else if (link == BossLink.Form)
                    Boss.forms.Add(new BossFormData { name = created, shields = Boss.initialShields });
                else
                    Boss.parts.Add(new BossPartData { name = created });
                _draft.Touch();
                _sheet.Close();
                onCreated(created);
            }, "editor-create");
        });
    }

    // Numbers of effects: fixed, from the fight, or calculated from two of them.
    private void OpenValue(FieldTarget target, FieldInfo field, string title)
    {
        object box = field.GetValue(target.Owner);
        var inner = new FieldTarget(box, _sheet.Refresh, () => Set(target, field, box));
        _sheet.Open(title, content =>
        {
            var value = (BossEffectValue)box;
            if (value.IsPlain && BossWords.GetPartner(target.Owner, field, Boss) is BossVariableData partner && partner.type == BossVariableType.YesNo)
                AddYesNo(content, partner.name, partner, value.constant, chosen =>
                {
                    inner.Find("constant").SetValue(box, chosen);
                    inner.WriteBack();
                });
            else
                AddSource(content, inner, Texts.Get("Wert"));

            value = (BossEffectValue)box;
            AddRow(content, inner, inner.Find("operation"), Texts.Get("Rechnen"));
            if (value.operation != BossOperation.None)
            {
                object second = value.second;
                FieldInfo secondField = inner.Find("second");
                AddSource(content, new FieldTarget(second, _sheet.Refresh, () =>
                {
                    secondField.SetValue(box, second);
                    inner.WriteBack();
                }), Texts.Get("Zweiter Wert"));
            }
            AddRow(content, inner, inner.Find("bonus"), Texts.Get("Dazu"));
            AddRow(content, inner, inner.Find("perDifficulty"), Texts.Get("Dazu je Schwierigkeitsgrad über Fortgeschritten"));
            if (value.operation != BossOperation.None || value.mode == BossEffectValue.Mode.Variable)
                AddRow(content, inner, inner.Find("rounding"), Texts.Get("Runden, wo ganze Zahlen nötig sind"));
            EditorParts.Text(content, "ed-sheet-text", Texts.Format($"Ergebnis: {BossWords.Describe(value)}"));
        }, target.Refresh);
    }

    // Numbers of cards are simpler: fixed, by chance or from the fight.
    private void OpenCardValue(FieldTarget target, FieldInfo field, string title)
    {
        int least = CardBlocks.MayBeNegative(target.Owner) ? -MostCardNumber : 0;
        _sheet.Open(title, content =>
        {
            var value = (EffectValue)field.GetValue(target.Owner);
            void Change(Action action)
            {
                action();
                Set(target, field, value);
            }
            EditorParts.Choice(content, Texts.Get("Wert"), BossWords.GetName(value.mode), () => PickEnum(Texts.Get("Wert"), value.mode, typeof(EffectValue.Mode), _ => true, chosen =>
            {
                Change(() => value.mode = (EffectValue.Mode)chosen);
                _sheet.Refresh();
            }));
            if (value.mode == EffectValue.Mode.Constant)
                EditorParts.Number(content, Texts.Get("Zahl"), value.constant, least, MostCardNumber, true, number => Change(() => value.constant = (int)number));
            if (value.mode != EffectValue.Mode.RandomRange)
                return;
            EditorParts.Number(content, Texts.Get("Von"), value.min, 0, MostCardNumber, true, number => Change(() => value.min = (int)number));
            EditorParts.Number(content, Texts.Get("Bis"), value.max, 0, MostCardNumber, true, number => Change(() => value.max = (int)number));
        }, target.Refresh);
    }

    private void AddSource(VisualElement parent, FieldTarget source, string caption)
    {
        FieldInfo mode = source.Find("mode");
        var current = (BossEffectValue.Mode)mode.GetValue(source.Owner);
        EditorParts.Choice(parent, caption, BossWords.GetName(current), () => PickEnum(caption, current, typeof(BossEffectValue.Mode), _ => true, chosen =>
        {
            source.Find("name").SetValue(source.Owner, string.Empty);
            mode.SetValue(source.Owner, chosen);
            source.WriteBack();
            if (Equals(chosen, BossEffectValue.Mode.Variable) && !Equals(current, BossEffectValue.Mode.Variable))
                Open(source, source.Find("name"));
            else
                source.Refresh();
        }));
        switch (current)
        {
            case BossEffectValue.Mode.Constant:
                AddRow(parent, source, source.Find("constant"), Texts.Get("Zahl"));
                break;
            case BossEffectValue.Mode.RandomRange:
                AddRow(parent, source, source.Find("min"), Texts.Get("Von"));
                AddRow(parent, source, source.Find("max"), Texts.Get("Bis"));
                break;
            case BossEffectValue.Mode.Variable:
                AddRow(parent, source, source.Find("name"), Texts.Get("Variable"));
                break;
            case BossEffectValue.Mode.PartHealth:
                FieldInfo part = source.Find("name");
                string name = (string)part.GetValue(source.Owner);
                string all = Texts.Get("alle zusammen");
                EditorParts.Choice(parent, Texts.Get("Körperteil"), string.IsNullOrEmpty(name) ? all : name, () => PickName(Texts.Get("Körperteil"), BossLink.Part, name, all, chosen =>
                {
                    part.SetValue(source.Owner, chosen);
                    source.WriteBack();
                    source.Refresh();
                }));
                break;
            case BossEffectValue.Mode.MarkedShields:
                AddRow(parent, source, source.Find("mark"), Texts.Get("Zeichen"));
                break;
        }
    }

    private static void AddYesNo(VisualElement parent, string caption, BossVariableData variable, float value, Action<float> onChosen) =>
        EditorParts.Options(parent, caption, new[] { variable.Describe(0), variable.Describe(1) }, value != 0 ? 1 : 0, chosen => onChosen(chosen));

    // The Yes or No variable whose value this field holds, or null.
    private BossVariableData GetYesNo(object owner, FieldInfo field)
    {
        BossVariableData variable = owner is BossVariableData data && field.Name == "start" ? data
            : owner is BossVariableTrigger trigger && field.Name == "reaches" ? Boss.FindVariable(trigger.variable) : null;
        return variable?.type == BossVariableType.YesNo ? variable : null;
    }

    private bool IsWhole(object owner) => owner is BossVariableData data && data.type != BossVariableType.Decimal
        || owner is BossVariableTrigger trigger && Boss.FindVariable(trigger.variable)?.type == BossVariableType.Whole;

    private static (int Min, int Max) GetRange(FieldInfo field)
    {
        if (field.GetCustomAttribute<RangeAttribute>() is RangeAttribute range)
            return ((int)range.min, (int)range.max);
        if (field.GetCustomAttribute<MinAttribute>() is MinAttribute least)
            return ((int)least.min, MostNumber);
        return (MayBeNegative.Contains(field.Name) || MayBeNegative.Contains($"{field.DeclaringType.Name}.{field.Name}") ? -MostNumber : 0, MostNumber);
    }
}
