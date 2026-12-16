using SkipMaster.ContestApi;

namespace SkipMaster.Simulation.Tests;

internal class ScriptedSemesterRandom : ISemesterRandom
{
    private readonly int[] _ruleChoices;
    private readonly double[][] _rollsByDay;

    public ScriptedSemesterRandom(int[] ruleChoices, params double[][] rollsByDay)
    {
        _ruleChoices = ruleChoices;
        _rollsByDay = rollsByDay;
    }

    public IRandomSource CreateForRules()
    {
        return new ScriptedRandomSource(_ruleChoices);
    }

    public IRandomSource CreateForLesson(int day, Subject subject)
    {
        return new ScriptedRandomSource(_rollsByDay[day - 1][(int)subject]);
    }
}

internal class ScriptedRandomSource : IRandomSource
{
    private readonly Queue<int> _choices = new Queue<int>();
    private readonly Queue<double> _rolls = new Queue<double>();

    public ScriptedRandomSource(int[] choices)
    {
        _choices = new Queue<int>(choices);
    }

    public ScriptedRandomSource(params double[] rolls)
    {
        _rolls = new Queue<double>(rolls);
    }

    public int Next(int maxExclusive)
    {
        int value = _choices.Dequeue();
        if (value < 0 || value >= maxExclusive)
        {
            throw new InvalidOperationException($"Значение {value} вне диапазона [0, {maxExclusive}).");
        }

        return value;
    }

    public double NextDouble()
    {
        return _rolls.Dequeue();
    }
}
