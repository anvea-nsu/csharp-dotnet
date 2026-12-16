using SkipMaster.Simulation;

namespace SkipMaster.HistoryApi;

internal class SemesterQuestions
{
    private readonly object _lock = new object();
    private readonly List<bool?[]> _days = new List<bool?[]>();
    private int _completedDays;

    private TaskCompletionSource _dayCompleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool Record(int day, int subject, bool asked)
    {
        lock (_lock)
        {
            if (day > _completedDays + 1)
            {
                return false;
            }
            if (day > _days.Count)
            {
                _days.Add(new bool?[Subjects.Count]);
            }
            bool?[] answers = _days[day - 1];
            if (answers[subject].HasValue && answers[subject].Value != asked)
            {
                return false;
            }
            answers[subject] = asked;
            if (day == _completedDays + 1 && Array.IndexOf(answers, null) == -1)
            {
                _completedDays = day;
                _dayCompleted.SetResult();
                _dayCompleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            }
            return true;
        }
    }

    public async Task<IResult> WaitForDayAsync(int day, CancellationToken token)
    {
        Task ready;
        lock (_lock)
        {
            if (day <= _completedDays)
            {
                return ReadDay(day);
            }
            if (day != _completedDays + 1)
            {
                return Results.Conflict();
            }
            ready = _dayCompleted.Task;
        }

        try
        {
            await ready.WaitAsync(TimeSpan.FromSeconds(5), token);
        }
        catch (TimeoutException)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
        return ReadDay(day);
    }

    public IResult ReadDay(int day)
    {
        lock (_lock)
        {
            if (day > _days.Count)
            {
                return Results.NotFound();
            }
            if (day > _completedDays)
            {
                return Results.Conflict();
            }
            bool[] answers = new bool[Subjects.Count];
            for (int i = 0; i < Subjects.Count; i++)
            {
                answers[i] = _days[day - 1][i].Value;
            }
            return Results.Ok(answers);
        }
    }

    public IResult ReadSubject(int day, int subject)
    {
        lock (_lock)
        {
            if (day > _days.Count || !_days[day - 1][subject].HasValue)
            {
                return Results.NotFound();
            }
            return Results.Ok(_days[day - 1][subject].Value);
        }
    }
}
