// Source of randomness for the rules, so tests and replays can control every roll.
public interface IRandom
{
    // Returns a value from min (inclusive) to max (exclusive).
    int Range(int minInclusive, int maxExclusive);
}
