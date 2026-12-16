namespace SkipMaster.Simulation;

public interface IRandomSource
{
    int Next(int maxExclusive);

    double NextDouble();
}
