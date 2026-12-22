using System.Globalization;

namespace SkipMaster.ConsoleApp;

public static class CommandLineOptionsParser
{
    public static CommandLineOptions Parse(string[] args)
    {
        CommandLineOptions options = new CommandLineOptions();

        int i = 0;
        while (i < args.Length)
        {
            string argument = args[i];

            if (argument == "--strategy" || argument == "-s")
            {
                options.StrategyName = GetValue(args, i);
                i += 2;
            }
            else if (argument == "--seed")
            {
                string seedText = GetValue(args, i);
                long seed;
                if (!long.TryParse(seedText, NumberStyles.Integer, CultureInfo.InvariantCulture, out seed))
                {
                    throw new InvalidCommandLineOptionsException($"Seed должен быть целым числом: «{seedText}».");
                }

                options.HasSeed = true;
                options.Seed = seed;
                i += 2;
            }
            else if (argument == "--semesters" || argument == "-n")
            {
                string countText = GetValue(args, i);
                int count;
                if (!int.TryParse(countText, NumberStyles.Integer, CultureInfo.InvariantCulture, out count) || count < 1)
                {
                    throw new InvalidCommandLineOptionsException($"Число семестров должно быть положительным целым: «{countText}».");
                }

                options.SemesterCount = count;
                i += 2;
            }
            else if (argument == "--http")
            {
                options.Http = true;
                i++;
            }
            else if (argument == "--trace")
            {
                options.Trace = true;
                i += 1;
            }
            else if (argument == "--reveal")
            {
                options.Reveal = true;
                i += 1;
            }
            else if (argument == "--help" || argument == "-h")
            {
                options.ShowHelp = true;
                i += 1;
            }
            else
            {
                throw new InvalidCommandLineOptionsException($"Неизвестный аргумент «{argument}».");
            }
        }

        if (options.SemesterCount > 1 && (options.Trace || options.Reveal))
        {
            throw new InvalidCommandLineOptionsException("--trace и --reveal работают только для одного семестра.");
        }

        if (options.Http && (options.SemesterCount > 1 || options.Reveal))
        {
            throw new InvalidCommandLineOptionsException("В режиме --http доступен один семестр со скрытыми правилами.");
        }
        if (options.Http && options.HasSeed)
        {
            throw new InvalidCommandLineOptionsException("В режиме --http seed задаётся при запуске преподавателей.");
        }
        return options;
    }

    private static string GetValue(string[] args, int index)
    {
        if (index + 1 >= args.Length)
        {
            throw new InvalidCommandLineOptionsException($"После «{args[index]}» нужно значение.");
        }

        return args[index + 1];
    }
}
