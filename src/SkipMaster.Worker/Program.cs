using System.Data.Common;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SkipMaster.ContestApi;
using SkipMaster.Persistence;
using SkipMaster.Simulation;
using SkipMaster.Strategies;

namespace SkipMaster.Worker;

public static class Program
{
    private const string HelpText = "Использование: SkipMaster.Worker [new | resume <id>] [--strategy <имя>] [--seed <число>] [--DayInterval <чч:мм:сс>]";

    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        if (args.Length == 1 && (args[0] == "--help" || args[0] == "-h"))
        {
            Console.WriteLine(HelpText);
            Console.WriteLine($"Стратегии: {StrategyCatalog.ListNames()}.");
            return 0;
        }

        HostApplicationBuilderSettings hostSettings = new HostApplicationBuilderSettings();
        hostSettings.ContentRootPath = AppContext.BaseDirectory;
        hostSettings.DisableDefaults = true;
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(hostSettings);
        builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);
        builder.Configuration.AddEnvironmentVariables();
        builder.Logging.AddConfiguration(builder.Configuration.GetSection("Logging"));
        builder.Logging.AddConsole();

        WorkerSettings settings;
        try
        {
            bool startNew = args.Length > 0 && args[0] == "new";
            bool resume = args.Length > 0 && args[0] == "resume";
            Guid id = Guid.Empty;
            int firstOption = 0;
            if (resume)
            {
                if (args.Length < 2 || !Guid.TryParse(args[1], out id))
                {
                    throw new ArgumentException("Для resume нужен идентификатор семестра.");
                }
                firstOption = 2;
            }
            else if (startNew)
            {
                firstOption = 1;
            }

            ApplyArguments(builder.Configuration, args, firstOption, resume);
            StoredSemester saved = null;
            if (startNew || resume)
            {
                string connection = builder.Configuration.GetConnectionString("SkipMaster");
                if (string.IsNullOrWhiteSpace(connection))
                {
                    throw new ArgumentException("Задайте строку подключения ConnectionStrings__SkipMaster.");
                }

                SemesterStore store = new SemesterStore(connection);
                await store.InitializeAsync();
                if (resume)
                {
                    saved = await store.ResumeAsync(id);
                    builder.Configuration["Seed"] = saved.Seed.ToString(CultureInfo.InvariantCulture);
                    builder.Configuration["Strategy"] = saved.StrategyName;
                }

                settings = new WorkerSettings(builder.Configuration);
                if (startNew)
                {
                    saved = await store.StartAsync(settings.Seed, settings.StrategyName);
                }
                builder.Services.AddSingleton(store);
                builder.Services.AddSingleton(saved);
                builder.Services.AddSingleton(saved.Semester);
                Console.WriteLine($"Семестр: {saved.Id} | Прожито дней: {saved.Semester.Progress.DaysCompleted}");
            }
            else
            {
                settings = new WorkerSettings(builder.Configuration);
                builder.Services.AddSingleton<Semester>(CreateSemester);
            }
        }
        catch (ArgumentException exception)
        {
            Console.Error.WriteLine(exception.Message);
            Console.Error.WriteLine(HelpText);
            return 1;
        }
        catch (Exception exception) when (exception is InvalidOperationException || exception is DbException || exception is InvalidDataException)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }

        builder.Services.AddSingleton(settings);
        builder.Services.AddSingleton<ISkipStrategy>(StrategyCatalog.Create(settings.StrategyName));
        builder.Services.AddSingleton<ProgressPrinter>();
        if (!Console.IsInputRedirected)
        {
            builder.Services.AddHostedService<KeyboardService>();
        }

        builder.Services.AddHostedService<SemesterService>();
        using IHost host = builder.Build();
        await host.RunAsync();
        return Environment.ExitCode;
    }

    private static Semester CreateSemester(IServiceProvider services)
    {
        WorkerSettings settings = services.GetRequiredService<WorkerSettings>();
        ISkipStrategy strategy = services.GetRequiredService<ISkipStrategy>();
        return new Semester(settings.Seed, strategy, dayLimit: null);
    }

    private static void ApplyArguments(ConfigurationManager configuration, string[] args, int firstOption, bool resume)
    {
        for (int i = firstOption; i < args.Length; i += 2)
        {
            string key;
            switch (args[i].ToLowerInvariant())
            {
                case "--strategy":
                case "-s":
                    key = "Strategy";
                    break;
                case "--seed":
                    key = "Seed";
                    break;
                case "--dayinterval":
                    key = "DayInterval";
                    break;
                default:
                    throw new ArgumentException($"Неизвестный аргумент «{args[i]}».");
            }

            if (i + 1 >= args.Length)
            {
                throw new ArgumentException($"После «{args[i]}» нужно значение.");
            }

            if (resume && (key == "Seed" || key == "Strategy"))
            {
                throw new ArgumentException("При продолжении seed и стратегия берутся из сохранения.");
            }
            configuration[key] = args[i + 1];
        }
    }
}
