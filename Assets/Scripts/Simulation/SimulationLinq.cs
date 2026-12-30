using System;
using System.Collections.Generic;

// The first item with the highest or lowest value, or null. Unity does not have MaxBy yet.
internal static class SimulationLinq
{
    public static T Highest<T>(this IEnumerable<T> items, Func<T, float> getValue)
    {
        T best = default;
        float bestValue = 0;
        bool isFirst = true;
        foreach (T item in items)
        {
            float value = getValue(item);
            if (!isFirst && value <= bestValue)
                continue;
            (best, bestValue, isFirst) = (item, value, false);
        }
        return best;
    }

    public static T Lowest<T>(this IEnumerable<T> items, Func<T, float> getValue) => items.Highest(item => -getValue(item));
}
