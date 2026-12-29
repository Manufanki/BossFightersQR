using System;
using UnityEngine.UIElements;

// One seat at the table: empty, reserved, or the portrait of a hero facing its player.
public sealed class SeatView : Button
{
    private readonly VisualElement _portrait;
    private readonly VisualElement _class;
    private readonly Label _name;
    private string _portraitArt;
    private string _classArt;

    public SeatView(int seat, Action onTap) : base(onTap)
    {
        name = $"seat-{seat}";
        AddToClassList("seat");
        AddToClassList($"seat-{seat}");

        var turned = new VisualElement { pickingMode = PickingMode.Ignore };
        turned.AddToClassList("seat-content");
        Add(turned);
        _portrait = AddPart(turned, new VisualElement(), "seat-portrait");
        _class = AddPart(turned, new VisualElement(), "seat-class");
        _name = AddPart(turned, new Label(), "seat-name");
    }

    public void Show(PartyMember member, bool isChosen, bool isWanted)
    {
        EnableInClassList("seat--chosen", isChosen);
        EnableInClassList("seat--wanted", isWanted && member == null);
        ShowArt(_portrait, ref _portraitArt, member == null ? null : HeroCatalog.GetArtClass(member.hero));
        ShowArt(_class, ref _classArt, member == null ? null : HeroCatalog.GetArtClass(member.heroClass));
        _name.text = member?.name ?? string.Empty;
        _name.style.display = _name.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
    }

    private static T AddPart<T>(VisualElement parent, T part, string className) where T : VisualElement
    {
        part.pickingMode = PickingMode.Ignore;
        part.AddToClassList(className);
        parent.Add(part);
        return part;
    }

    private static void ShowArt(VisualElement element, ref string shown, string artClass)
    {
        if (shown != null)
            element.RemoveFromClassList(shown);
        if (artClass != null)
            element.AddToClassList(artClass);
        shown = artClass;
        element.style.display = artClass != null ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
