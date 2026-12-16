using SkipMaster.ContestApi;

namespace SkipMaster.Strategies;

public static class StrategyCatalog
{
    public const string InferenceName = "inference";
    public const string AlwaysAttendName = "always-attend";
    public const string SkipEverythingName = "skip-everything";

    public const string DefaultName = InferenceName;

    public static readonly string[] Names = { InferenceName, AlwaysAttendName, SkipEverythingName };

    public static bool Contains(string name)
    {
        foreach (string knownName in Names)
        {
            if (string.Equals(knownName, name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static ISkipStrategy Create(string name)
    {
        if (string.Equals(name, InferenceName, StringComparison.OrdinalIgnoreCase))
        {
            return new InferenceStrategy();
        }

        if (string.Equals(name, AlwaysAttendName, StringComparison.OrdinalIgnoreCase))
        {
            return new AlwaysAttendStrategy();
        }

        if (string.Equals(name, SkipEverythingName, StringComparison.OrdinalIgnoreCase))
        {
            return new SkipEverythingStrategy();
        }

        throw new ArgumentException($"Неизвестная стратегия «{name}».");
    }

    public static string ListNames()
    {
        return string.Join(", ", Names);
    }
}
