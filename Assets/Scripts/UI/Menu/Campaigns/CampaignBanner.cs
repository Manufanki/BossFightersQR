using System;
using UnityEngine.UIElements;

// The card of a campaign in a list, with its picture made of a place and a figure.
public static class CampaignBanner
{
    public static BannerCard Create(string title, StoryImage image, Action onTap, string note = null)
    {
        var card = new BannerCard(title, null, onTap);
        card.Q<Label>("banner-title").enableRichText = false;
        card.Picture.Add(new StoryPictureView(image));
        if (!string.IsNullOrEmpty(note))
            EditorParts.Text(card, "banner-note", note);
        return card;
    }
}
