using System;

// Default randomness; pass a seed to reproduce a fight.
public sealed class SystemRandom : IRandom
{
    private readonly Random _random;

    public SystemRandom() => _random = new Random();
    public SystemRandom(int seed) => _random = new Random(seed);

    public int Range(int minInclusive, int maxExclusive) =>
        maxExclusive <= minInclusive ? minInclusive : _random.Next(minInclusive, maxExclusive);
}
