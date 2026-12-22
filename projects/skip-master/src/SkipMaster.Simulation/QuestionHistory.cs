using SkipMaster.ContestApi;

namespace SkipMaster.Simulation;

public class QuestionHistory : IQuestionHistory
{
    private readonly Dictionary<int, bool[]> _askedByDay = new Dictionary<int, bool[]>();

    public Task RecordAsync(int day, Subject subject, bool asked)
    {
        Record(day, subject, asked);
        return Task.CompletedTask;
    }

    public Task<bool[]> GetAskedOnDayAsync(int day)
    {
        return Task.FromResult(GetAskedOnDay(day));
    }

    public bool[] GetAskedOnDay(int day)
    {
        if (day == 0)
        {
            return new bool[Subjects.Count];
        }

        bool[] asked;
        if (!_askedByDay.TryGetValue(day, out asked))
        {
            throw new InvalidOperationException($"За день {day} в истории ещё ничего нет.");
        }

        return (bool[])asked.Clone();
    }

    public void Record(int day, Subject subject, bool asked)
    {
        bool[] askedOnDay;
        if (!_askedByDay.TryGetValue(day, out askedOnDay))
        {
            askedOnDay = new bool[Subjects.Count];
            _askedByDay[day] = askedOnDay;
        }

        askedOnDay[(int)subject] = asked;
    }
}
