using UnityEngine.UIElements;

// Translates the texts that stand in the UXML files. Called once for every loaded UI tree, before
// the views fill in everything else.
public static class UiTexts
{
    public static void Translate(VisualElement root) => root.Query<TextElement>().ForEach(element =>
    {
        if (!string.IsNullOrEmpty(element.text))
            element.text = Texts.Get(element.text);
    });
}
