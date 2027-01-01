using System;
using UnityEngine;
using UnityEngine.UIElements;

// A wide framed picture with a title: a campaign, a boss or an editor.
public sealed class BannerCard : Button
{
    public BannerCard(string title, Texture2D picture, Action onTap) : base(onTap)
    {
        AddToClassList("banner-card");
        if (picture != null)
            Picture.style.backgroundImage = new StyleBackground(picture);
        Add(Picture);

        var label = new Label(title) { name = "banner-title", pickingMode = PickingMode.Ignore };
        label.AddToClassList("banner-title");
        Add(label);
    }

    public VisualElement Picture { get; } = CreatePicture();

    private static VisualElement CreatePicture()
    {
        var picture = new VisualElement { pickingMode = PickingMode.Ignore };
        picture.AddToClassList("banner-picture");
        return picture;
    }

    // The star in the corner: the rank of the group, or of a defeated boss.
    public BannerCard WithStar(int number)
    {
        AddStar(this, number, "banner-star");
        return this;
    }

    // Greys the picture out behind a lock with the rank needed to open it.
    public BannerCard Locked(int requiredRank)
    {
        AddToClassList("banner-card--locked");
        SetEnabled(false);
        var padlock = new VisualElement { name = "banner-lock", pickingMode = PickingMode.Ignore };
        padlock.AddToClassList("banner-lock");
        Add(padlock);
        AddStar(padlock, requiredRank, "banner-lock-star");
        return this;
    }

    // For parts of the game that do not exist yet.
    public BannerCard ComingSoon()
    {
        AddToClassList("banner-card--locked");
        SetEnabled(false);
        var note = new Label(Texts.Get("Kommt später")) { pickingMode = PickingMode.Ignore };
        note.AddToClassList("banner-note");
        Add(note);
        return this;
    }

    private static void AddStar(VisualElement parent, int number, string className) =>
        parent.Add(new StarLabel(number, className) { name = "banner-star" });
}
