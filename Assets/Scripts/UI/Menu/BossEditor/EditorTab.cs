using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

// What the pages of the editor share.
public sealed class EditorTools
{
    public BossDraft Draft;
    public EditorSheet Sheet;
    public FieldEditor Fields;
    public BlockEditor Blocks;
    public BossPictures Pictures;
    public FightPreview Preview;
    public MonsterBuilder Builder;

    // Builds the lists and inputs of the current page again.
    public Action Refresh;
    // On phones: from the list to what was tapped.
    public Action OpenDetail;
    public Action CloseDetail;
}

// One page of the editor. The screen owns the three columns; the page fills them.
public abstract class EditorTab
{
    protected EditorTools Tools { get; }
    protected BossDraft Draft => Tools.Draft;
    protected BossData Boss => Tools.Draft.Data;

    public abstract string Title { get; }
    public abstract string Name { get; }
    // Pages without a list start with their inputs.
    public virtual bool HasList => true;
    public virtual bool HasPreview => true;
    // The part of the boss whose mistakes belong here.
    public abstract BossArea? Area { get; }

    protected EditorTab(EditorTools tools) => Tools = tools;

    public virtual void BuildList(VisualElement list) { }
    public abstract void BuildForm(VisualElement form);
    public virtual void BuildPreview(VisualElement preview) { }
    // The boss has changed and is saved.
    public virtual void RefreshPreview() { }
    // The page is left.
    public virtual void Leave() { }
    // Jumps to a mistake.
    public virtual void Select(int index) { }

    protected void AddItem(VisualElement list, string title, string detail, string art, bool isSelected, bool hasProblem, Action onTap)
    {
        Button item = EditorParts.Button(list, string.Empty, "ed-item", () =>
        {
            onTap();
            Tools.Refresh();
            Tools.OpenDetail();
        }, "editor-item");
        item.EnableInClassList("ed-item--selected", isSelected);
        if (!string.IsNullOrEmpty(art))
            EditorParts.Picture(item, "ed-item-art", art);
        VisualElement text = EditorParts.Box("ed-item-text", item);
        text.pickingMode = PickingMode.Ignore;
        EditorParts.Text(text, "ed-item-title", title);
        if (!string.IsNullOrEmpty(detail))
            EditorParts.Text(text, "ed-item-detail", detail);
        if (hasProblem)
            EditorParts.Text(item, "ed-dot", "!");
    }

    // Copy, move and delete for an entry of a list.
    protected void AddListButtons<T>(VisualElement form, List<T> all, int index, Action<int> select, Func<T, T> copy, Action<Action> delete)
    {
        VisualElement row = EditorParts.Box("ed-buttons", form);
        void Apply(Action change, int now)
        {
            change();
            select(now);
            Draft.Touch();
            Tools.Refresh();
        }
        void Move(int to)
        {
            T part = all[index];
            Apply(() =>
            {
                all.RemoveAt(index);
                all.Insert(to, part);
            }, to);
        }
        EditorParts.Button(row, Texts.Get("Kopieren"), "ed-button", () => Apply(() => all.Insert(index + 1, copy(all[index])), index + 1), "editor-copy");
        if (index > 0)
            EditorParts.Button(row, Texts.Get("Nach oben"), "ed-button", () => Move(index - 1));
        if (index < all.Count - 1)
            EditorParts.Button(row, Texts.Get("Nach unten"), "ed-button", () => Move(index + 1));
        EditorParts.Button(row, Texts.Get("Löschen"), "ed-button", () => delete(() =>
        {
            Apply(() => all.RemoveAt(index), Math.Max(0, index - 1));
            Tools.CloseDetail();
        }), "editor-delete").AddToClassList("ed-button--danger");
    }
}
