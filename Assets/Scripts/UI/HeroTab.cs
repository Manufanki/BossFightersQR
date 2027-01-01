using System;
using UnityEngine.UIElements;

// One hero in the row above the decks or the loot: portrait, name and a number.
public sealed class HeroTab : Button
{
    private readonly Label _count;

    public PartyMember Member { get; }

    public HeroTab(PartyMember member, Action onTap) : base(onTap)
    {
        Member = member;
        name = "deck-hero";
        AddToClassList("deck-hero");
        var picture = new VisualElement { pickingMode = PickingMode.Ignore };
        picture.AddToClassList("deck-hero-picture");
        picture.AddToClassList(HeroCatalog.GetArtClass(member.hero));
        Add(picture);
        var title = new Label(string.IsNullOrWhiteSpace(member.name) ? GameText.GetName(member.hero, member.heroClass) : member.name) { pickingMode = PickingMode.Ignore };
        title.AddToClassList("deck-hero-name");
        Add(title);
        _count = new Label { name = "deck-hero-count", pickingMode = PickingMode.Ignore };
        _count.AddToClassList("deck-hero-count");
        Add(_count);
    }

    public void Show(string count, bool isComplete, bool isOpen)
    {
        _count.text = count;
        _count.EnableInClassList("deck-count--small", !isComplete);
        EnableInClassList("deck-hero--open", isOpen);
    }

    public static string GetShortName(PartyMember member) =>
        string.IsNullOrWhiteSpace(member.name) ? GameText.GetName(member.hero) : member.name;
}
