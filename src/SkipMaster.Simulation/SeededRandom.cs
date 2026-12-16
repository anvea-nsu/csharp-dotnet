namespace SkipMaster.Simulation;

public class SeededRandom : IRandomSource
{
    private ulong _state;

    public SeededRandom(ulong seed)
    {
        _state = seed;
    }

    public double NextDouble()
    {
        return (NextULong() >> 11) * (1.0 / (1UL << 53));
    }

    public int Next(int maxExclusive)
    {
        return (int)(((NextULong() >> 32) * (ulong)maxExclusive) >> 32);
    }

    public static ulong Mix(ulong z)
    {
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
        return z ^ (z >> 31);
    }

    private ulong NextULong()
    {
        _state += 0x9E3779B97F4A7C15;
        return Mix(_state);
    }
}
