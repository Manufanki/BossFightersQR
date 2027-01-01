using System;
using System.Linq;
using UnityEngine.UIElements;

// All groups on this device. A tap on a group plays with it.
public sealed class GroupListScreen : MenuScreen
{
    private readonly GroupStore _groups;
    private readonly Action<HeroGroup> _onChoose;
    private readonly Action<HeroGroup> _onEdit;
    private readonly Label _hint;
    private readonly VisualElement _list;

    public GroupListScreen(VisualElement root, GroupStore groups, Action onBack, Action<HeroGroup> onChoose, Action<HeroGroup> onEdit, Action<string> onJoin)
        : base(root, "group-list-screen")
    {
        _groups = groups;
        _onChoose = onChoose;
        _onEdit = onEdit;
        _hint = root.Q<Label>("group-list-hint");
        _list = root.Q("group-list");
        BindClick(root.Q<Button>("group-list-back-button"), onBack);
        TextField code = root.Q<TextField>("lobby-code-input");
        code.textEdition.placeholder = Texts.Get("Code der Lobby");
        code.value = string.Empty;
        BindClick(root.Q<Button>("join-lobby-button"), () =>
        {
            if (OnlineLobby.CleanCode(code.text).Length > 0)
                onJoin(code.text);
        });
        BindClick(root.Q<Button>("new-group-button"), () => onEdit(groups.Create()));
    }

    public void Refresh()
    {
        _hint.text = _groups.Groups.Count == 0
            ? Texts.Get("Legt eine Gruppe an. Sie merkt sich eure Helden, eure Plätze, euren Rang und die besiegten Bosse.")
            : Texts.Get("Wer spielt? Tippt auf eure Gruppe.");
        _list.Clear();
        foreach (HeroGroup group in _groups.Groups)
            _list.Add(CreateRow(group));
    }

    private VisualElement CreateRow(HeroGroup group)
    {
        var row = new VisualElement { name = "group-row" };
        row.AddToClassList("group-row");
        row.EnableInClassList("group-row--active", group == _groups.Active);

        var choose = new Button(() => _onChoose(group)) { name = "choose-group-button" };
        choose.AddToClassList("group-choose");
        choose.Add(new StarLabel(group.rank, "group-star"));
        var text = new VisualElement { pickingMode = PickingMode.Ignore };
        text.AddToClassList("group-text");
        text.Add(CreateLabel(group.name, "group-name"));
        text.Add(CreateLabel(DescribeMembers(group), "group-members"));
        choose.Add(text);
        row.Add(choose);

        var edit = new Button(() => _onEdit(group)) { name = "edit-group-button", text = Texts.Get("Ändern") };
        edit.AddToClassList("group-edit");
        row.Add(edit);
        return row;
    }

    private static string DescribeMembers(HeroGroup group) => group.members.Count == 0
        ? Texts.Get("Noch keine Helden")
        : string.Join(", ", group.members.Select(member =>
            string.IsNullOrWhiteSpace(member.name) ? GameText.GetName(member.hero, member.heroClass) : member.name));

    private static Label CreateLabel(string text, string className)
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(className);
        return label;
    }
}
