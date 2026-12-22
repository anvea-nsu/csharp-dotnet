using SkipMaster.ContestApi;

namespace SkipMaster.Simulation;

public class SemesterRandom : ISemesterRandom
{
    private const ulong RulesStream = 1;
    private const ulong LessonStream = 2;

    private readonly long _seed;

    public SemesterRandom(long seed)
    {
        _seed = seed;
    }

    public IRandomSource CreateForRules()
    {
        return new SeededRandom(MixSeed(RulesStream, 0, 0));
    }

    public IRandomSource CreateForLesson(int day, Subject subject)
    {
        return new SeededRandom(MixSeed(LessonStream, (ulong)day, (ulong)subject));
    }

    private ulong MixSeed(ulong stream, ulong a, ulong b)
    {
        ulong state = SeededRandom.Mix(unchecked((ulong)_seed));
        state = SeededRandom.Mix(state ^ stream);
        state = SeededRandom.Mix(state ^ a);
        return SeededRandom.Mix(state ^ b);
    }
}
