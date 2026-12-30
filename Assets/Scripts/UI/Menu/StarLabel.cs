using UnityEngine.UIElements;

// The golden star with a number: the rank of a group, a boss or a lock.
public sealed class StarLabel : Label
{
    public StarLabel(int number, params string[] classNames) : base(number.ToString())
    {
        pickingMode = PickingMode.Ignore;
        AddToClassList("star");
        foreach (string className in classNames)
            AddToClassList(className);
    }
}
