using SkipMaster.ContestApi;

namespace SkipMaster.Strategies;

public class AlwaysAttendStrategy : ISkipStrategy
{
    public string Name
    {
        get { return "AlwaysAttend"; }
    }

    public bool[] DecideDay(int day, IReadOnlyStudentHistory history)
    {
        return new bool[] { true, true, true, true, true, true };
    }
}
