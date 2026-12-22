using System.Diagnostics;
using System.Globalization;
using System.Text;
using SkipMaster.ContestApi;
using SkipMaster.Simulation;
using SkipMaster.Strategies;

namespace SkipMaster.ConsoleApp;

public static class Program
{
    private static readonly string HelpText =
        "Мастер прогулов 80-го уровня — прогон семестра для одной стратегии.\n"
        + "\n"
        + "Использование:\n"
        + "  skipmaster [--strategy <имя>] [--seed <число>] [--trace] [--reveal]\n"
        + "  skipmaster --http [--strategy <имя>] [--trace]\n"
        + "  skipmaster --semesters <n> [--strategy <имя>] [--seed <число>]\n"
        + "\n"
        + "Параметры:\n"
        + "  --strategy, -s <имя>  стратегия: " + StrategyCatalog.ListNames() + " (по умолчанию " +
            StrategyCatalog.DefaultName + ")\n"
        + "  --seed <число>        seed семестра; один и тот же seed даёт один и тот же семестр\n"
        + "  --http                обращаться к шести преподавателям по HTTP\n"
        + "  --trace               печатать каждый день\n"
        + "  --reveal              после семестра показать скрытые правила преподавателей\n"
        + "  --semesters, -n <n>   прогнать n семестров (seed, seed+1, …) и вывести среднее\n"
        + "  --help, -h            эта справка";

    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        CommandLineOptions options;
        try
        {
            options = CommandLineOptionsParser.Parse(args);
        }
        catch (InvalidCommandLineOptionsException exception)
        {
            Console.Error.WriteLine(exception.Message);
            Console.Error.WriteLine();
            Console.Error.WriteLine(HelpText);
            return 1;
        }

        if (options.ShowHelp)
        {
            Console.WriteLine(HelpText);
            return 0;
        }

        if (!StrategyCatalog.Contains(options.StrategyName))
        {
            Console.Error.WriteLine($"Неизвестная стратегия «{options.StrategyName}». Доступны: {StrategyCatalog.ListNames()}.");
            return 1;
        }

        if (options.Http)
        {
            try
            {
                await RunHttpSemesterAsync(options);
                return 0;
            }
            catch (Exception exception) when (exception is HttpRequestException || exception is TaskCanceledException ||
                exception is InvalidOperationException || exception is FormatException || exception is System.Text.Json.JsonException)
            {
                Console.Error.WriteLine($"Ошибка HTTP-семестра: {exception.Message}");
                return 1;
            }
        }

        long seed;
        if (options.HasSeed)
        {
            seed = options.Seed;
        }
        else
        {
            seed = Random.Shared.Next();
        }

        if (options.SemesterCount == 1)
        {
            ISkipStrategy strategy = StrategyCatalog.Create(options.StrategyName);
            Semester semester = new Semester(seed, strategy);
            await RunOneSemesterAsync(semester, strategy.Name, seed, options.Trace, options.Reveal);
        }
        else
        {
            RunManySemesters(options.StrategyName, seed, options.SemesterCount);
        }

        return 0;
    }

    private static async Task RunHttpSemesterAsync(CommandLineOptions options)
    {
        Guid id = Guid.NewGuid();
        using HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        ITeacher[] teachers = new ITeacher[Subjects.Count];
        foreach (Subject subject in Subjects.All)
        {
            teachers[(int)subject] = new HttpTeacher(client, subject, id);
        }

        ISkipStrategy strategy = StrategyCatalog.Create(options.StrategyName);
        Semester semester = new Semester(strategy, teachers);
        Console.WriteLine($"Семестр: {id}");
        await RunOneSemesterAsync(semester, strategy.Name, null, options.Trace, false);
    }

    private static async Task RunOneSemesterAsync(Semester semester, string strategyName, long? seed, bool trace, bool reveal)
    {
        ResultPrinter.PrintHeader(strategyName, seed);
        if (trace)
        {
            Console.WriteLine();
        }

        DayResult lastDay = null;
        while (!semester.IsOver)
        {
            lastDay = await semester.PlayNextDayAsync();
            if (trace)
            {
                ResultPrinter.PrintDay(lastDay);
            }
        }

        ResultPrinter.PrintSemesterResult(semester, lastDay);
        if (reveal)
        {
            ResultPrinter.PrintRules(semester.Rules);
        }
    }

    private static void RunManySemesters(string strategyName, long firstSeed, int semesterCount)
    {
        List<StudentProgress> results = new List<StudentProgress>();
        string strategyDisplayName = "";
        Stopwatch stopwatch = Stopwatch.StartNew();

        for (int i = 0; i < semesterCount; i++)
        {
            ISkipStrategy strategy = StrategyCatalog.Create(strategyName);
            strategyDisplayName = strategy.Name;

            Semester semester = new Semester(firstSeed + i, strategy);
            semester.PlayToEnd();
            results.Add(semester.Progress);
        }

        stopwatch.Stop();
        ResultPrinter.PrintManySemestersSummary(strategyDisplayName, firstSeed, results, stopwatch.Elapsed);
    }
}
