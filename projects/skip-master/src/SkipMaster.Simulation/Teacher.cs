using SkipMaster.ContestApi;

namespace SkipMaster.Simulation;

public class Teacher : ITeacher
{
    private readonly TeacherRule _rule;
    private readonly IQuestionHistory _questionHistory;
    private readonly ISemesterRandom _random;

    public Teacher(Subject subject, TeacherRule rule, IQuestionHistory questionHistory, ISemesterRandom random)
    {
        Subject = subject;
        _rule = rule;
        _questionHistory = questionHistory;
        _random = random;
    }

    public Subject Subject { get; }

    public async Task<bool> HoldLessonAsync(int day, bool studentAttends)
    {
        bool[] askedYesterday = await _questionHistory.GetAskedOnDayAsync(day - 1);

        bool asked = _rule.ShouldAsk(askedYesterday, _random.CreateForLesson(day, Subject));

        await _questionHistory.RecordAsync(day, Subject, asked);
        return asked;
    }
}
