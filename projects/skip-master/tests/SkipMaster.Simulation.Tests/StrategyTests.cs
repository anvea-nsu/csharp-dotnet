using SkipMaster.ContestApi;
using SkipMaster.Strategies;

namespace SkipMaster.Simulation.Tests;

public class StrategyTests
{
    private static readonly bool[] AttendAll = { true, true, true, true, true, true };
    private static readonly bool[] SkipAll = new bool[Subjects.Count];

    [Test]
    public void InferenceAttendsEverySubjectOnTheFirstDay()
    {
        InferenceStrategy strategy = new InferenceStrategy();
        Assert.That(strategy.DecideDay(1, new StudentHistory()), Is.EqualTo(AttendAll));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void InferenceRespondsToConsistentQuestions(bool alwaysAsked)
    {
        bool[] questions = new bool[Subjects.Count];
        Array.Fill(questions, alwaysAsked);
        StudentHistory history = new StudentHistory();
        for (int day = 1; day <= 20; day++)
        {
            history.AddDay(AttendAll, questions);
        }

        InferenceStrategy strategy = new InferenceStrategy();
        Assert.That(strategy.DecideDay(21, history), Is.EqualTo(questions));
    }

    [TestCase(Subject.Calculus)]
    [TestCase(Subject.LinearAlgebra)]
    [TestCase(Subject.DiscreteMath)]
    [TestCase(Subject.Programming)]
    [TestCase(Subject.Physics)]
    [TestCase(Subject.English)]
    public void InferenceAttendsOnlyTheSubjectThatKeepsAsking(Subject subject)
    {
        bool[] questions = new bool[Subjects.Count];
        questions[(int)subject] = true;
        StudentHistory history = new StudentHistory();
        for (int day = 1; day <= 20; day++)
        {
            history.AddDay(AttendAll, questions);
        }

        InferenceStrategy strategy = new InferenceStrategy();
        Assert.That(strategy.DecideDay(21, history), Is.EqualTo(questions));
    }

    [Test]
    public void InferenceUsesSurvivalToRecognizeQuietLessonsItSkipped()
    {
        bool[] attendance = { true, true, true, true, true, false };
        StudentHistory history = new StudentHistory();
        for (int day = 1; day <= 20; day++)
        {
            history.AddDay(attendance, attendance);
        }

        Assert.That(history.WasAsked(20, Subject.English), Is.Null);
        InferenceStrategy strategy = new InferenceStrategy();
        Assert.That(strategy.DecideDay(21, history), Is.EqualTo(attendance));
    }

    [Test]
    public void InferencePredictsPhysicsFromThePreviousCalculusLesson()
    {
        StudentHistory history = new StudentHistory();
        bool calculusAskedYesterday = false;
        bool[] questions = new bool[Subjects.Count];
        for (int day = 1; day <= 24; day++)
        {
            questions[(int)Subject.Calculus] = day % 2 == 1;
            questions[(int)Subject.Physics] = calculusAskedYesterday;
            history.AddDay(AttendAll, questions);
            calculusAskedYesterday = questions[(int)Subject.Calculus];
        }

        InferenceStrategy strategy = new InferenceStrategy();
        Assert.That(strategy.DecideDay(25, history), Is.EqualTo(new bool[] { true, false, false, false, false, false }));

        questions[(int)Subject.Calculus] = true;
        questions[(int)Subject.Physics] = false;
        history.AddDay(AttendAll, questions);
        Assert.That(strategy.DecideDay(26, history), Is.EqualTo(new bool[] { true, false, false, false, true, false }));
    }

    [Test]
    public void FixedStrategiesKeepTheirDecisionsWithAndWithoutObservations()
    {
        StudentHistory history = new StudentHistory();
        AlwaysAttendStrategy attend = new AlwaysAttendStrategy();
        SkipEverythingStrategy skip = new SkipEverythingStrategy();

        Assert.That(attend.DecideDay(1, history), Is.EqualTo(AttendAll));
        Assert.That(skip.DecideDay(1, history), Is.EqualTo(SkipAll));
        history.AddDay(AttendAll, new bool[] { true, false, false, true, false, true });
        Assert.That(attend.DecideDay(2, history), Is.EqualTo(AttendAll));
        Assert.That(skip.DecideDay(2, history), Is.EqualTo(SkipAll));
    }
}
