using System;
using UnityEngine;
using UnityEngine.UIElements;

// One virtual card: name, own drawing, the symbols of its effects and its text. The layout and the
// sizes are in CardStyle.uss: "card" is a tile, "card--hand" and "card--large" change it.
public sealed class CardView : Button
{
    private const string SelectedClass = "card--selected";

    private readonly Label _badge;

    public CardData Card { get; }

    public CardView(CardData card, Action onTap = null, string sizeClass = null) : base(onTap)
    {
        Card = card;
        name = "card";
        RemoveFromClassList("unity-button");
        AddToClassList("card");
        AddToClassList($"card--{GetColor(card)}");
        if (sizeClass != null)
            AddToClassList(sizeClass);

        var title = new Label(card.cardName) { name = "card-name", pickingMode = PickingMode.Ignore };
        title.AddToClassList("card-name");
        Add(title);

        VisualElement picture = AddElement(this, "card-picture");
        if (card.picture != null)
            picture.style.backgroundImage = new StyleBackground(card.picture);

        VisualElement symbols = AddElement(this, "card-symbols");
        foreach (CardSymbol symbol in CardSymbol.GetAll(card))
        {
            VisualElement element = AddElement(symbols, "card-symbol");
            element.AddToClassList(symbol.ArtClass);
            if (symbol.IsSupport)
                AddElement(element, "card-symbol-plus");
            var value = new Label(symbol.Text) { pickingMode = PickingMode.Ignore };
            value.AddToClassList("card-symbol-value");
            element.Add(value);
        }

        var text = new Label(card.description) { pickingMode = PickingMode.Ignore };
        text.AddToClassList("card-text");
        Add(text);

        if (card.lootStars > 0)
            Add(new StarLabel(card.lootStars, "card-star") { pickingMode = PickingMode.Ignore });

        _badge = new Label { name = "card-badge", pickingMode = PickingMode.Ignore };
        _badge.AddToClassList("card-badge");
        _badge.style.display = DisplayStyle.None;
        Add(_badge);
    }

    // The badge says what the choice means, e.g. its position. Empty or null hides it.
    public void SetSelected(bool isSelected, string badge = null)
    {
        EnableInClassList(SelectedClass, isSelected);
        _badge.text = badge;
        _badge.style.display = string.IsNullOrEmpty(badge) ? DisplayStyle.None : DisplayStyle.Flex;
    }

    public bool IsSelected => ClassListContains(SelectedClass);

    // The colour of the name bar: what the card is mainly good for.
    private static string GetColor(CardData card)
    {
        foreach (CardEffect effect in card.effects)
            switch (effect)
            {
                case AttackCardEffect attack when attack.damageType.IsAttack(): return attack.damageType.ToString().ToLowerInvariant();
                case SupportCardEffect support: return support.damageType.ToString().ToLowerInvariant();
                case ProtectionCardEffect _: return "protection";
                case HealCardEffect heal when !heal.healing.IsNegative: return "heal";
            }
        return "special";
    }

    private static VisualElement AddElement(VisualElement parent, string ussClass)
    {
        var element = new VisualElement { pickingMode = PickingMode.Ignore };
        element.AddToClassList(ussClass);
        parent.Add(element);
        return element;
    }
}
