using SkipMaster.ContestApi;

namespace SkipMaster.Strategies;

public class SkipEverythingStrategy : ISkipStrategy
{
    public string Name
    {
        get { return "SkipEverything"; }
    }

    public bool[] DecideDay(int day, IReadOnlyStudentHistory history)
    {
        return new bool[] { false, false, false, false, false, false };
    }
}
