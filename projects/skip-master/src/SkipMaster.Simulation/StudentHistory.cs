using SkipMaster.ContestApi;

namespace SkipMaster.Simulation;

public class StudentHistory : IReadOnlyStudentHistory
{
    private readonly List<bool[]> _attendedByDay = new List<bool[]>();
    private readonly List<bool[]> _askedWhileAttendingByDay = new List<bool[]>();

    public int DayCount
    {
        get { return _attendedByDay.Count; }
    }

    public void AddDay(bool[] attended, bool[] asked)
    {
        bool[] askedWhileAttending = new bool[Subjects.Count];
        for (int i = 0; i < Subjects.Count; i++)
        {
            askedWhileAttending[i] = attended[i] && asked[i];
        }

        _attendedByDay.Add((bool[])attended.Clone());
        _askedWhileAttendingByDay.Add(askedWhileAttending);
    }

    public bool Attended(int day, Subject subject)
    {
        if (day < 1 || day > DayCount)
        {
            return false;
        }

        return _attendedByDay[day - 1][(int)subject];
    }

    public bool? WasAsked(int day, Subject subject)
    {
        if (!Attended(day, subject))
        {
            return null;
        }

        return _askedWhileAttendingByDay[day - 1][(int)subject];
    }
}
