using SkipMaster.ContestApi;
using SkipMaster.Strategies;

namespace SkipMaster.Simulation.Tests;

public class SemesterTests
{
    [TestCase(true, false, 1, false)]
    [TestCase(true, true, 1, false)]
    [TestCase(false, false, 2, false)]
    [TestCase(false, true, 0, true)]
    public void OneLessonDeterminesPleasureAndExpulsion(bool attend, bool asked, int pleasure, bool expelled)
    {
        bool[] attendance = { true, true, true, true, true, attend };
        double[] rolls = { 0.9, 0.9, 0.9, 0.9, 0.9, 0.9 };
        if (asked)
        {
            rolls[(int)Subject.English] = 0.1;
        }

        ScriptedSemesterRandom random = new ScriptedSemesterRandom(new int[Subjects.Count], rolls);
        Semester semester = new Semester(random, new AttendancePlan(attendance), null);
        DayResult day = semester.PlayNextDay();

        Assert.That(day.Attended, Is.EqualTo(attendance));
        Assert.That(day.Asked[(int)Subject.English], Is.EqualTo(asked));
        Assert.That(day.Expelled, Is.EqualTo(expelled));
        Assert.That(day.PleasureAfterDay, Is.EqualTo(pleasure));
        Assert.That(semester.IsOver, Is.EqualTo(expelled));
        Assert.That(semester.Progress.AveragePleasurePerDay, Is.EqualTo(pleasure));
    }

    [Test]
    public void ExpulsionErasesEarlierPleasureAndStopsAllFurtherDays()
    {
        double[] quiet = { 0.9, 0.9, 0.9, 0.9, 0.9, 0.9 };
        double[] caught = { 0.9, 0.9, 0.9, 0.9, 0.9, 0.1 };
        ScriptedSemesterRandom random = new ScriptedSemesterRandom(new int[Subjects.Count], quiet, quiet, caught);
        Semester semester = new Semester(random, new SkipEverythingStrategy(), null);

        Assert.That(semester.PlayNextDay().PleasureAfterDay, Is.EqualTo(7));
        Assert.That(semester.PlayNextDay().PleasureAfterDay, Is.EqualTo(14));
        semester.PlayToEnd();

        Assert.That(semester.Progress.Expelled, Is.True);
        Assert.That(semester.Progress.Pleasure, Is.Zero);
        Assert.That(semester.Progress.AveragePleasurePerDay, Is.Zero);
        Assert.Throws<InvalidOperationException>(delegate { semester.PlayNextDay(); });
        Assert.That(semester.Progress.DaysCompleted, Is.EqualTo(3));
    }

    [Test]
    public void TeachersUsePreviousDayEvenWhenTheSourceTeacherHasAlreadyTaughtToday()
    {
        int[] rules =
        {
            0,
            1, (int)Subject.Calculus,
            2, (int)Subject.Calculus, 0,
            0, 0, 0
        };
        double[] first = { 0.1, 0.9, 0.9, 0.9, 0.9, 0.9 };
        double[] quiet = { 0.9, 0.9, 0.9, 0.9, 0.9, 0.9 };
        ScriptedSemesterRandom random = new ScriptedSemesterRandom(rules, first, quiet, quiet);
        Semester semester = new Semester(random, new AlwaysAttendStrategy(), 3);

        Assert.That(semester.PlayNextDay().Asked, Is.EqualTo(new bool[] { true, false, false, false, false, false }));
        Assert.That(semester.PlayNextDay().Asked, Is.EqualTo(new bool[] { false, true, true, false, false, false }));
        Assert.That(semester.PlayNextDay().Asked, Is.EqualTo(new bool[] { false, false, true, false, false, false }));
        Assert.That(semester.Progress.Expelled, Is.False);
        Assert.That(semester.IsOver, Is.True);
    }

    private class AttendancePlan : ISkipStrategy
    {
        private readonly bool[] _attendance;

        public AttendancePlan(bool[] attendance)
        {
            _attendance = attendance;
        }

        public string Name
        {
            get { return "AttendancePlan"; }
        }

        public bool[] DecideDay(int day, IReadOnlyStudentHistory history)
        {
            return _attendance;
        }
    }
}
