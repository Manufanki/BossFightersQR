using UnityEngine.UIElements;

// A number that pops up over a boss or a hero: red for lost health, green for healing. It grows
// into place, stays for a moment and floats away. The movement is in BossFightStyle.uss.
public static class ChangeNumber
{
    // Milliseconds after it appeared
    private const int FloatStart = 1000;
    private const int End = 1600;

    // Several numbers in the same layer stand below each other.
    public static void Show(VisualElement layer, int change)
    {
        if (change == 0)
            return;

        var number = new Label(change > 0 ? $"+{change}" : change.ToString()) { name = "change-number", pickingMode = PickingMode.Ignore };
        number.AddToClassList("change-number");
        number.AddToClassList(change > 0 ? "change-number--healing" : "change-number--damage");
        layer.Add(number);
        number.schedule.Execute(() => number.AddToClassList("change-number--shown")).StartingIn(20);
        number.schedule.Execute(() => number.AddToClassList("change-number--gone")).StartingIn(FloatStart);
        number.schedule.Execute(number.RemoveFromHierarchy).StartingIn(End);
    }
}
