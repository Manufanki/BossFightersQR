using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// One group: name, rank and what the rank means for its heroes.
public sealed class GroupScreen : MenuScreen
{
    private readonly GroupStore _groups;
    private readonly HeroCardRegistry _cards;
    private readonly Func<IReadOnlyList<Player>> _getPlayers;
    private readonly TextField _name;
    private readonly Label _star;
    private readonly StepperRow _rank;
    private readonly VisualElement _heroes;

    private HeroGroup _group;

    // The players are those of the active group, with the cards of its rank.
    public GroupScreen(VisualElement root, GroupStore groups, HeroCardRegistry cards, Func<IReadOnlyList<Player>> getPlayers, MenuPopup popup,
        Action onBack, Action onTable, Action onOnline, Action onNext) : base(root, "group-screen")
    {
        _groups = groups;
        _cards = cards;
        _getPlayers = getPlayers;
        _star = root.Q<Label>("group-rank-star");
        _heroes = root.Q("group-heroes");
        _name = root.Q<TextField>("group-name-input");
        _name.textEdition.placeholder = Texts.Get("Name der Gruppe");
        _name.isDelayed = true;
        Bind(() => _name.RegisterValueChangedCallback(HandleName), () => _name.UnregisterValueChangedCallback(HandleName));

        VisualElement rankRow = root.Q("group-rank-row");
        rankRow.Clear();
        _rank = new StepperRow(Texts.Get("Rang"), ChangeRank);
        rankRow.Add(_rank);

        BindClick(root.Q<Button>("group-back-button"), () => Leave(onBack));
        BindClick(root.Q<Button>("group-table-button"), () => Leave(onTable));
        BindClick(root.Q<Button>("group-online-button"), () => Leave(onOnline));
        BindClick(root.Q<Button>("group-next-button"), () => Leave(onNext));
        BindClick(root.Q<Button>("delete-group-button"), () => popup.Show(Texts.Get("Gruppe löschen?"),
            Texts.Format($"„{_group.name}“ wird mit Rang und besiegten Bossen gelöscht. Das lässt sich nicht rückgängig machen."),
            new[] { new MenuPopup.Option(Texts.Get("Löschen"), "art-trash", () => Delete(onBack)) }));
    }

    public void Refresh(HeroGroup group)
    {
        _group = group;
        _name.SetValueWithoutNotify(group.name);
        ShowRank();
    }

    private void HandleName(ChangeEvent<string> change) => Rename(change.newValue);

    // A group always keeps a name.
    private void Rename(string name)
    {
        if (!string.IsNullOrWhiteSpace(name))
            _group.name = name.Trim();
        _name.SetValueWithoutNotify(_group.name);
        _groups.Save();
    }

    // A tap on a button does not always end the text input first, e.g. on phones.
    private void Leave(Action onLeft)
    {
        Rename(_name.text);
        onLeft();
    }

    private void Delete(Action onDeleted)
    {
        _groups.Delete(_group);
        onDeleted();
    }

    private void ChangeRank(int step)
    {
        _group.SetRank(_group.rank + step);
        _groups.Save();
        ShowRank();
    }

    private void ShowRank()
    {
        _star.text = _group.rank.ToString();
        _rank.ShowValue(_group.rank.ToString());

        _heroes.Clear();
        foreach (Player player in _getPlayers())
            AddHero(player);
        if (_heroes.childCount == 0)
            AddLine(Texts.Get("Noch keine Helden. Nehmt Platz am Tisch."), "group-hero-values");
    }

    private void AddHero(Player player)
    {
        AddLine(player.DisplayName, "group-hero-name");
        if (!player.HasKnownCards)
            return;

        string cards = Texts.Format($"{_cards.GetCard(player.HeroType, _group.rank).Title} und {_cards.GetCard(player.ClassType, _group.rank).Title}");
        AddLine(Texts.Format($"{cards}\n{player.MaxHealth} Leben, {player.BaseHandLimit} Handkarten"), "group-hero-values");
    }

    private void AddLine(string text, string className)
    {
        var label = new Label(text);
        label.AddToClassList(className);
        _heroes.Add(label);
    }
}
