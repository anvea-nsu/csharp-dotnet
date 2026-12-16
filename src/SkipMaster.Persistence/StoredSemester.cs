using SkipMaster.Simulation;

namespace SkipMaster.Persistence;

public class StoredSemester
{
    internal StoredSemester(Guid id, long seed, string strategyName, Semester semester)
    {
        Id = id;
        Seed = seed;
        StrategyName = strategyName;
        Semester = semester;
    }

    public Guid Id { get; }
    public long Seed { get; }
    public string StrategyName { get; }
    public Semester Semester { get; }
}
