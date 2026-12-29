using UnityEngine;
using UnityEngine.UIElements;

// One full-screen page of the menu.
public abstract class MenuScreen : UiView
{
    protected VisualElement Screen { get; }

    protected MenuScreen(VisualElement root, string name)
    {
        Screen = root.Q(name);
    }

    public virtual void SetActive(bool isActive) => SetVisible(Screen, isActive);

    // Without a picture the USS background stays visible.
    protected static void ShowBackdrop(VisualElement element, Texture2D texture) =>
        element.style.backgroundImage = texture != null ? new StyleBackground(texture) : new StyleBackground(StyleKeyword.Null);
}
