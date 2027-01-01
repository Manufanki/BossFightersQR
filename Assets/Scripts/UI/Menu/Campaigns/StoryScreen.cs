using UnityEngine.UIElements;

// The story between the fights, one page after the other.
public sealed class StoryScreen : MenuScreen
{
    private StoryShow _show;
    private int _page;

    public StoryScreen(VisualElement root) : base(root, "story-screen") => Bind(() => { }, Screen.Clear);

    // At least one page.
    public void Refresh(StoryShow show)
    {
        _show = show;
        _page = 0;
        ShowPage();
    }

    public override void SetActive(bool isActive)
    {
        base.SetActive(isActive);
        if (!isActive)
            Screen.Clear();
    }

    private void ShowPage()
    {
        Screen.Clear();
        Screen.Add(new StoryPageView(_show, _page, Continue, _show.OnDone));
    }

    private void Continue()
    {
        if (++_page < _show.Pages.Count)
            ShowPage();
        else
            _show.OnDone();
    }
}
