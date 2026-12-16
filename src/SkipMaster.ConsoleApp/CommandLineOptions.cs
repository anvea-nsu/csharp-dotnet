using SkipMaster.Strategies;

namespace SkipMaster.ConsoleApp;

public class CommandLineOptions
{
    public string StrategyName { get; set; } = StrategyCatalog.DefaultName;

    public bool HasSeed { get; set; }

    public long Seed { get; set; }

    public int SemesterCount { get; set; } = 1;

    public bool Http { get; set; }

    public bool Trace { get; set; }

    public bool Reveal { get; set; }

    public bool ShowHelp { get; set; }
}
