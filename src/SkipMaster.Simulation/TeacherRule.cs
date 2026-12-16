namespace SkipMaster.Simulation;

public abstract class TeacherRule
{
    public abstract bool ShouldAsk(bool[] askedYesterday, IRandomSource random);

    public abstract string Describe();
}
