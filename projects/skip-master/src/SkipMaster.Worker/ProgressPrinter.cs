using System.Globalization;
using SkipMaster.ContestApi;
using SkipMaster.Simulation;

namespace SkipMaster.Worker;

public class ProgressPrinter
{
    private readonly WorkerSettings _settings;
    private readonly ISkipStrategy _strategy;

    public ProgressPrinter(WorkerSettings settings, ISkipStrategy strategy)
    {
        _settings = settings;
        _strategy = strategy;
    }

    public void PrintHeader()
    {
        Console.WriteLine($"Стратегия: {_strategy.Name}");
        Console.WriteLine($"Seed: {_settings.Seed}");
        if (!Console.IsInputRedirected)
        {
            Console.WriteLine("Нажмите любую клавишу для остановки.");
        }
    }

    public void PrintDay(DayResult day, StudentProgress progress)
    {
        string average = progress.AveragePleasurePerDay.ToString("0.00", CultureInfo.InvariantCulture);
        Console.WriteLine($"День {day.Day} | общее удовольствие: {progress.Pleasure} | среднее удовольствие в день: {average}");
        if (day.Expelled)
        {
            Console.WriteLine($"Вылет: день {day.Day}, спросили на прогулянной паре: {Subjects.FormatList(day.GetCaughtSkipping())}.");
        }
    }
}
