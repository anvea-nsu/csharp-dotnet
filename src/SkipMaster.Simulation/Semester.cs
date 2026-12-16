using SkipMaster.ContestApi;

namespace SkipMaster.Simulation;

public class Semester
{
    public const int DefaultDayCount = 100;

    private readonly ISkipStrategy _strategy;
    private readonly QuestionHistory _questionHistory = new QuestionHistory();
    private readonly ITeacher[] _teachers;
    private readonly StudentHistory _studentHistory = new StudentHistory();

    public Semester(long seed, ISkipStrategy strategy)
        : this(seed, strategy, DefaultDayCount)
    {
    }

    public Semester(long seed, ISkipStrategy strategy, int? dayLimit)
        : this(new SemesterRandom(seed), strategy, dayLimit)
    {
    }

    public Semester(ISemesterRandom random, ISkipStrategy strategy, int? dayLimit)
        : this(random, strategy, dayLimit, RuleGenerator.Generate(random.CreateForRules()))
    {
    }

    public Semester(ISemesterRandom random, ISkipStrategy strategy, int? dayLimit, TeacherRule[] rules)
    {
        if (dayLimit.HasValue && dayLimit.Value < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(dayLimit));
        }

        Rules = (TeacherRule[])rules.Clone();

        _teachers = new ITeacher[Subjects.Count];
        for (int i = 0; i < Subjects.Count; i++)
        {
            _teachers[i] = new Teacher((Subject)i, Rules[i], _questionHistory, random);
        }

        _strategy = strategy;
        DayCount = dayLimit;
        Progress = new StudentProgress();
    }

    public Semester(ISkipStrategy strategy, ITeacher[] teachers)
    {
        if (teachers.Length != Subjects.Count)
        {
            throw new ArgumentException("Нужен преподаватель для каждого предмета.");
        }
        _teachers = (ITeacher[])teachers.Clone();
        for (int i = 0; i < Subjects.Count; i++)
        {
            if (_teachers[i] == null || _teachers[i].Subject != (Subject)i)
            {
                throw new ArgumentException("Порядок преподавателей должен соответствовать Subject.");
            }
        }
        _strategy = strategy;
        Rules = Array.Empty<TeacherRule>();
        DayCount = DefaultDayCount;
        Progress = new StudentProgress();
    }

    public TeacherRule[] Rules { get; }

    public int? DayCount { get; }

    public StudentProgress Progress { get; }

    public bool IsOver
    {
        get
        {
            return Progress.Expelled || (DayCount.HasValue && Progress.DaysCompleted >= DayCount.Value);
        }
    }

    public DayResult PlayNextDay()
    {
        return PlayNextDayAsync().GetAwaiter().GetResult();
    }

    public async Task<DayResult> PlayNextDayAsync()
    {
        if (IsOver)
        {
            throw new InvalidOperationException("Семестр уже закончился.");
        }

        int day = Progress.DaysCompleted + 1;

        bool[] attended = _strategy.DecideDay(day, _studentHistory);
        if (attended == null || attended.Length != Subjects.Count)
        {
            throw new InvalidOperationException($"Стратегия «{_strategy.Name}» на день {day} вернула не {Subjects.Count} решений.");
        }

        attended = (bool[])attended.Clone();

        bool[] asked = new bool[Subjects.Count];
        for (int i = 0; i < Subjects.Count; i++)
        {
            asked[i] = await _teachers[i].HoldLessonAsync(day, attended[i]);
        }

        _studentHistory.AddDay(attended, asked);
        Progress.AddDay(attended, asked);

        return new DayResult(day, attended, asked, Progress.Pleasure, Progress.Expelled);
    }

    public void RestoreDay(int day, bool[] attended, bool[] asked)
    {
        if (IsOver || day != Progress.DaysCompleted + 1)
        {
            throw new InvalidOperationException("Нарушен порядок сохранённых дней семестра.");
        }

        if (attended.Length != Subjects.Count || asked.Length != Subjects.Count)
        {
            throw new ArgumentException("Нужны данные по всем шести предметам.");
        }

        for (int i = 0; i < Subjects.Count; i++)
        {
            _questionHistory.Record(day, (Subject)i, asked[i]);
        }

        _studentHistory.AddDay(attended, asked);
        Progress.AddDay(attended, asked);
    }

    public void PlayToEnd()
    {
        while (!IsOver)
        {
            PlayNextDay();
        }
    }
}
