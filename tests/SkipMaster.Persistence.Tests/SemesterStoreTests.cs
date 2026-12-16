using Microsoft.EntityFrameworkCore;
using SkipMaster.Simulation;
using SkipMaster.Strategies;
using Testcontainers.PostgreSql;

namespace SkipMaster.Persistence.Tests;

public class SemesterStoreTests
{
    private PostgreSqlContainer _postgres;
    private string _connection;

    [OneTimeSetUp]
    public async Task OpenDatabase()
    {
        _connection = Environment.GetEnvironmentVariable("SKIPMASTER_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(_connection))
        {
            _postgres = new PostgreSqlBuilder("postgres:18").Build();
            await _postgres.StartAsync();
            _connection = _postgres.GetConnectionString();
        }

        await new SemesterStore(_connection).InitializeAsync();
    }

    [OneTimeTearDown]
    public async Task CloseDatabase()
    {
        if (_postgres != null)
        {
            await _postgres.DisposeAsync();
        }
    }

    [TestCase(42L, "inference", 25)]
    [TestCase(6L, "inference", 8)]
    [TestCase(-42L, "always-attend", 0)]
    public async Task RestoredSemesterMatchesEveryRemainingDay(long seed, string strategy, int pauseDay)
    {
        Semester reference = new Semester(seed, StrategyCatalog.Create(strategy));
        SemesterStore store = new SemesterStore(_connection);
        StoredSemester first = await store.StartAsync(seed, strategy);
        for (int day = 1; day <= pauseDay; day++)
        {
            DayResult result = first.Semester.PlayNextDay();
            AssertDay(reference.PlayNextDay(), result);
            await store.SaveDayAsync(first.Id, result);
        }

        SemesterStore reopened = new SemesterStore(_connection);
        StoredSemester restored = await reopened.ResumeAsync(first.Id);
        Assert.That(restored.Id, Is.EqualTo(first.Id));
        Assert.That(restored.StrategyName, Is.EqualTo(strategy));
        Assert.That(restored.Seed, Is.EqualTo(seed));
        Assert.That(restored.Semester.DayCount, Is.EqualTo(reference.DayCount));
        AssertProgress(reference.Progress, restored.Semester.Progress);
        for (int subject = 0; subject < Subjects.Count; subject++)
        {
            Assert.That(restored.Semester.Rules[subject].Describe(), Is.EqualTo(reference.Rules[subject].Describe()));
        }

        while (!reference.IsOver)
        {
            DayResult result = restored.Semester.PlayNextDay();
            AssertDay(reference.PlayNextDay(), result);
            await reopened.SaveDayAsync(first.Id, result);
        }

        AssertProgress(reference.Progress, restored.Semester.Progress);
        Assert.ThrowsAsync<InvalidOperationException>(async delegate { await reopened.ResumeAsync(first.Id); });
    }

    [Test]
    public async Task TwoWritersCannotCommitTheSameDayTwice()
    {
        SemesterStore store = new SemesterStore(_connection);
        StoredSemester first = await store.StartAsync(42, "always-attend");
        StoredSemester second = await store.ResumeAsync(first.Id);
        DayResult firstDay = first.Semester.PlayNextDay();
        DayResult competingDay = second.Semester.PlayNextDay();
        await store.SaveDayAsync(first.Id, firstDay);
        Assert.ThrowsAsync<InvalidOperationException>(async delegate { await store.SaveDayAsync(second.Id, competingDay); });

        StoredSemester restored = await store.ResumeAsync(first.Id);
        AssertProgress(first.Semester.Progress, restored.Semester.Progress);
        AssertDay(first.Semester.PlayNextDay(), restored.Semester.PlayNextDay());
    }

    [Test]
    public async Task InvalidDayRollsBackAndTheValidDayCanStillBeSaved()
    {
        SemesterStore store = new SemesterStore(_connection);
        StoredSemester saved = await store.StartAsync(42, "always-attend");
        DayResult day = saved.Semester.PlayNextDay();
        DayResult incomplete = new DayResult(day.Day, day.Attended, Array.Empty<bool>(), day.PleasureAfterDay, day.Expelled);
        Assert.ThrowsAsync<DbUpdateException>(async delegate { await store.SaveDayAsync(saved.Id, incomplete); });

        StoredSemester restored = await store.ResumeAsync(saved.Id);
        Assert.That(restored.Semester.Progress.DaysCompleted, Is.Zero);
        await store.SaveDayAsync(saved.Id, day);
        restored = await store.ResumeAsync(saved.Id);
        AssertProgress(saved.Semester.Progress, restored.Semester.Progress);
    }

    private static void AssertDay(DayResult expected, DayResult actual)
    {
        Assert.That(actual.Day, Is.EqualTo(expected.Day));
        Assert.That(actual.Asked, Is.EqualTo(expected.Asked));
        Assert.That(actual.Attended, Is.EqualTo(expected.Attended));
        Assert.That(actual.PleasureAfterDay, Is.EqualTo(expected.PleasureAfterDay));
        Assert.That(actual.Expelled, Is.EqualTo(expected.Expelled));
    }

    private static void AssertProgress(StudentProgress expected, StudentProgress actual)
    {
        Assert.That(actual.DaysCompleted, Is.EqualTo(expected.DaysCompleted));
        Assert.That(actual.PiesEaten, Is.EqualTo(expected.PiesEaten));
        Assert.That(actual.SkippedClasses, Is.EqualTo(expected.SkippedClasses));
        Assert.That(actual.Pleasure, Is.EqualTo(expected.Pleasure));
        Assert.That(actual.Expelled, Is.EqualTo(expected.Expelled));
    }
}
