namespace SkipMaster.Simulation;

public class DayResult
{
    public DayResult(int day, bool[] attended, bool[] asked, int pleasureAfterDay, bool expelled)
    {
        Day = day;
        Attended = attended;
        Asked = asked;
        PleasureAfterDay = pleasureAfterDay;
        Expelled = expelled;
    }

    public int Day { get; }

    public bool[] Attended { get; }

    public bool[] Asked { get; }

    public int PleasureAfterDay { get; }

    public bool Expelled { get; }

    public bool[] GetSkipped()
    {
        bool[] skipped = new bool[Subjects.Count];
        for (int i = 0; i < Subjects.Count; i++)
        {
            skipped[i] = !Attended[i];
        }

        return skipped;
    }

    public bool[] GetCaughtSkipping()
    {
        bool[] caught = new bool[Subjects.Count];
        for (int i = 0; i < Subjects.Count; i++)
        {
            caught[i] = !Attended[i] && Asked[i];
        }

        return caught;
    }
}
