using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine.UIElements;

// Shows triggers, conditions and effects as sentences. Everything that can be changed is a chip:
// a tap opens the choice for it.
public sealed class BlockEditor
{
    private readonly EditorDraft _draft;
    private readonly EditorSheet _sheet;
    private readonly FieldEditor _fields;

    public BlockEditor(EditorDraft draft, EditorSheet sheet, FieldEditor fields)
    {
        _draft = draft;
        _sheet = sheet;
        _fields = fields;
    }

    // One block without buttons.
    public VisualElement AddBlock(VisualElement parent, object part, Action refresh)
    {
        BossBlock block = BossBlocks.Of(part);
        VisualElement row = EditorParts.Box("ed-block", parent);
        VisualElement head = EditorParts.Box("ed-block-head", row);
        EditorParts.Picture(head, "ed-block-art", block.Art);
        VisualElement sentence = EditorParts.Box("ed-sentence", head);
        var target = new FieldTarget(part, refresh);
        foreach (SentencePart piece in BossWords.GetSentence(part, _fields.Boss))
            AddPiece(sentence, target, piece);
        foreach (FieldInfo field in block.Extras.Where(field => BossWords.HasLabel(field) && BossWords.IsUsed(part, field.Name)))
        {
            EditorParts.Text(sentence, "ed-extra", $"{BossWords.GetLabel(field)}:");
            AddChip(sentence, target, field, BossWords.Describe(part, field, _fields.Boss));
        }
        AddInner(row, part, refresh);
        return head;
    }

    private void AddPiece(VisualElement sentence, FieldTarget target, SentencePart piece)
    {
        if (piece.Field != null)
        {
            AddChip(sentence, target, piece.Field, piece.Text);
            return;
        }
        // Single words, so the sentence can break everywhere.
        foreach (string word in piece.Text.Split(' ').Where(word => word.Length > 0))
            EditorParts.Text(sentence, "ed-word", word);
    }

    private void AddChip(VisualElement sentence, FieldTarget target, FieldInfo field, string text)
    {
        Button chip = EditorParts.Button(sentence, text, "ed-chip", () => _fields.Open(target, field), $"chip-{field.Name}");
        bool isNumber = field.FieldType == typeof(int) || field.FieldType == typeof(float) || field.FieldType == typeof(BossEffectValue) || field.FieldType == typeof(EffectValue);
        chip.EnableInClassList("ed-chip--number", isNumber);
        chip.EnableInClassList("ed-chip--missing", text == BossWords.GetName(StatusEffectType.None));
    }

    // Answers of a question and outcomes of a draw have effects of their own.
    private void AddInner(VisualElement parent, object part, Action refresh)
    {
        if (part is BossChoiceEffect choice)
        {
            for (int i = 0; i < choice.options.Count; i++)
            {
                BossChoiceOption option = choice.options[i];
                VisualElement box = AddBranch(parent, Texts.Format($"Antwort {i + 1}"), choice.options, i, refresh);
                EditorParts.Input(EditorParts.Row(box, Texts.Get("Text")), option.text, false, text =>
                {
                    option.text = text;
                    _draft.Touch();
                });
                AddList(box, option.effects, Texts.Get("Wirkung"), refresh);
            }
            AddBranchButton(parent, Texts.Get("+ Antwort"), () => choice.options.Add(new BossChoiceOption { text = Texts.Format($"Antwort {choice.options.Count + 1}") }), refresh);
        }
        else if (part is BossRandomEffect random)
        {
            for (int i = 0; i < random.outcomes.Count; i++)
            {
                BossRandomOutcome outcome = random.outcomes[i];
                VisualElement box = AddBranch(parent, Texts.Format($"Ausgang {i + 1}"), random.outcomes, i, refresh);
                _fields.AddRows(box, new FieldTarget(outcome, refresh), "weight");
                AddList(box, outcome.effects, Texts.Get("Wirkung"), refresh);
            }
            AddBranchButton(parent, Texts.Get("+ Ausgang"), () => random.outcomes.Add(new BossRandomOutcome()), refresh);
        }
    }

    private VisualElement AddBranch(VisualElement parent, string title, IList branches, int index, Action refresh)
    {
        VisualElement box = EditorParts.Box("ed-branch", parent);
        VisualElement head = EditorParts.Box("ed-branch-head", box);
        EditorParts.Text(head, "ed-branch-title", title);
        EditorParts.Icon(head, "art-trash", () => Remove(branches, index, refresh));
        return box;
    }

    private void AddBranchButton(VisualElement parent, string text, Action add, Action refresh) => EditorParts.Button(parent, text, "ed-add", () =>
    {
        add();
        _draft.Touch();
        refresh();
    });

    // A list of conditions or effects with everything to change it.
    public void AddList<T>(VisualElement parent, List<T> parts, string what, Action refresh) where T : class
    {
        for (int i = 0; i < parts.Count; i++)
        {
            int index = i;
            if (parts[i] == null)
                continue;
            VisualElement head = AddBlock(parent, parts[i], refresh);
            EditorParts.Icon(head, "art-icon-down", () => OpenMenu(parts, index, what, refresh), "block-menu");
        }
        EditorParts.Button(parent, $"+ {what}", "ed-add", () => PickKind<T>(what, block =>
        {
            parts.Add((T)block.Create());
            _draft.Touch();
            refresh();
        }), $"add-{what.ToLowerInvariant()}");
    }

    private void OpenMenu<T>(List<T> parts, int index, string what, Action refresh) where T : class
    {
        void Change(Action action)
        {
            action();
            _draft.Touch();
            refresh();
        }
        void Move(int to) => Change(() =>
        {
            T part = parts[index];
            parts.RemoveAt(index);
            parts.Insert(to, part);
        });

        var choices = new List<EditorChoice>();
        if (index > 0)
            choices.Add(new EditorChoice { Text = Texts.Get("Nach oben"), Art = "art-icon-up", OnChosen = () => Move(index - 1) });
        if (index < parts.Count - 1)
            choices.Add(new EditorChoice { Text = Texts.Get("Nach unten"), Art = "art-icon-down", OnChosen = () => Move(index + 1) });
        choices.Add(new EditorChoice { Text = Texts.Get("Kopieren"), Art = "art-icon-copy", OnChosen = () => Change(() => parts.Insert(index + 1, BossFormat.Copy(parts[index]))) });
        choices.Add(new EditorChoice { Text = Texts.Get("Entfernen"), Art = "art-trash", OnChosen = () => Remove(parts, index, refresh) });
        _sheet.Pick(what, choices);
    }

    private void Remove(IList parts, int index, Action refresh)
    {
        parts.RemoveAt(index);
        _draft.Touch();
        refresh();
    }

    public void PickKind<T>(string title, Action<BossBlock> onChosen, Type current = null) => _sheet.Pick(title, BossBlocks.Kinds(typeof(T)).Select(block => new EditorChoice
    {
        Text = block.Name,
        Group = block.Group,
        Art = block.Art,
        IsChosen = block.Type == current,
        OnChosen = () => onChosen(block)
    }).ToList());
}
