using System.Globalization;
using Microsoft.Extensions.Configuration;
using SkipMaster.Strategies;

namespace SkipMaster.Worker;

public class WorkerSettings
{
    public WorkerSettings(IConfiguration configuration)
    {
        StrategyName = configuration["Strategy"];
        if (StrategyName == null)
        {
            StrategyName = StrategyCatalog.DefaultName;
        }

        if (!StrategyCatalog.Contains(StrategyName))
        {
            throw new ArgumentException($"Неизвестная стратегия «{StrategyName}». Доступны: {StrategyCatalog.ListNames()}.");
        }

        string seedText = configuration["Seed"];
        if (seedText == null)
        {
            Seed = Random.Shared.Next();
        }
        else
        {
            long seed;
            if (!long.TryParse(seedText, NumberStyles.Integer, CultureInfo.InvariantCulture, out seed))
            {
                throw new ArgumentException($"Seed должен быть целым числом: «{seedText}».");
            }

            Seed = seed;
        }

        DayInterval = TimeSpan.FromSeconds(5);
        string intervalText = configuration["DayInterval"];
        if (intervalText != null)
        {
            TimeSpan interval;
            if (!TimeSpan.TryParse(intervalText, CultureInfo.InvariantCulture, out interval)
                || interval.TotalMilliseconds < 1 || interval.TotalMilliseconds > uint.MaxValue - 1)
            {
                throw new ArgumentException($"Недопустимый интервал между днями: «{intervalText}». Пример: 00:00:05.");
            }

            DayInterval = interval;
        }
    }

    public string StrategyName { get; }

    public long Seed { get; }

    public TimeSpan DayInterval { get; }
}
