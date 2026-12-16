using SkipMaster.ContestApi;

namespace SkipMaster.Simulation.Tests;

public class TeacherRuleTests
{
    [Test]
    public void RandomRuleAsksOnlyForRollsBelowHalf()
    {
        RandomRule rule = new RandomRule();
        ScriptedRandomSource random = new ScriptedRandomSource(0.5, 0.0, 0.99, 0.499);
        bool[] yesterday = new bool[Subjects.Count];

        Assert.That(rule.ShouldAsk(yesterday, random), Is.False);
        Assert.That(rule.ShouldAsk(yesterday, random), Is.True);
        Assert.That(rule.ShouldAsk(yesterday, random), Is.False);
        Assert.That(rule.ShouldAsk(yesterday, random), Is.True);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void CopyRuleFollowsOnlyItsChosenSubject(bool askedPhysics)
    {
        CopyRule rule = new CopyRule(Subject.Physics);
        bool[] yesterday = new bool[Subjects.Count];
        Array.Fill(yesterday, !askedPhysics);
        yesterday[(int)Subject.Physics] = askedPhysics;

        Assert.That(rule.ShouldAsk(yesterday, new ScriptedRandomSource()), Is.EqualTo(askedPhysics));
    }

    [TestCase(false, false, false)]
    [TestCase(false, true, true)]
    [TestCase(true, false, true)]
    [TestCase(true, true, false)]
    public void XorRuleAsksWhenExactlyOneChosenSubjectWasAsked(bool physics, bool english, bool expected)
    {
        XorRule rule = new XorRule(Subject.Physics, Subject.English);
        bool[] yesterday = new bool[Subjects.Count];
        yesterday[(int)Subject.Physics] = physics;
        yesterday[(int)Subject.English] = english;
        yesterday[(int)Subject.Calculus] = true;

        Assert.That(rule.ShouldAsk(yesterday, new ScriptedRandomSource()), Is.EqualTo(expected));
    }
}
