namespace SkipMaster.Simulation;

public class RandomRule : TeacherRule
{
    public const double Probability = 0.5;

    public override bool ShouldAsk(bool[] askedYesterday, IRandomSource random)
    {
        return random.NextDouble() < Probability;
    }

    public override string Describe()
    {
        return "спрашивает случайно с вероятностью 50%";
    }
}
