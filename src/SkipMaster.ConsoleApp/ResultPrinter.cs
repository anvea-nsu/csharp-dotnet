using SkipMaster.ContestApi;
using SkipMaster.Simulation;

namespace SkipMaster.ConsoleApp;

public static class ResultPrinter
{
    public static void PrintHeader(string strategyName, long? seed)
    {
        Console.WriteLine($"Стратегия: {strategyName}");
        if (seed.HasValue)
        {
            Console.WriteLine($"Seed: {seed.Value}");
        }
    }

    public static void PrintDay(DayResult day)
    {
        string line = "День " + day.Day.ToString().PadLeft(3)
            + " | прогул: " + Subjects.FormatList(day.GetSkipped())
            + " | спросили: " + Subjects.FormatList(day.Asked)
            + " | удовольствие: " + day.PleasureAfterDay;

        if (day.Expelled)
        {
            line += " | ВЫЛЕТ";
        }

        Console.WriteLine(line);
    }

    public static void PrintSemesterResult(Semester semester, DayResult lastDay)
    {
        StudentProgress progress = semester.Progress;

        Console.WriteLine();
        Console.WriteLine($"Прожито дней: {progress.DaysCompleted} из {semester.DayCount}");
        Console.WriteLine($"Прогуляно пар: {progress.SkippedClasses}, съедено пирожков: {progress.PiesEaten}");

        if (progress.Expelled)
        {
            Console.WriteLine($"Вылет: да, в день {lastDay.Day} — спросили на прогулянной паре: {Subjects.FormatList(lastDay.GetCaughtSkipping())}");
            Console.WriteLine($"Потеряно удовольствия: {progress.PleasureBeforeExpulsion}");
        }
        else
        {
            Console.WriteLine("Вылет: нет");
        }

        Console.WriteLine($"Общее удовольствие: {progress.Pleasure}");
        Console.WriteLine("Среднее удовольствие в день: " + progress.AveragePleasurePerDay.ToString("0.00"));
    }

    public static void PrintRules(TeacherRule[] rules)
    {
        Console.WriteLine();
        Console.WriteLine("Скрытые правила преподавателей:");
        for (int i = 0; i < Subjects.Count; i++)
        {
            Console.WriteLine($"  {Subjects.GetName((Subject)i)}: {rules[i].Describe()}");
        }
    }

    public static void PrintManySemestersSummary(string strategyName, long firstSeed, List<StudentProgress> results, TimeSpan elapsed)
    {
        int expelledCount = 0;
        long pleasureSum = 0;
        double averagePerDaySum = 0;
        int best = results[0].Pleasure;
        int worst = results[0].Pleasure;

        foreach (StudentProgress result in results)
        {
            if (result.Expelled)
            {
                expelledCount++;
            }

            pleasureSum += result.Pleasure;
            averagePerDaySum += result.AveragePleasurePerDay;
            best = Math.Max(best, result.Pleasure);
            worst = Math.Min(worst, result.Pleasure);
        }

        double averagePleasure = (double)pleasureSum / results.Count;
        double averagePerDay = averagePerDaySum / results.Count;
        double expelledPercent = 100.0 * expelledCount / results.Count;
        long lastSeed = firstSeed + results.Count - 1;

        Console.WriteLine($"Стратегия: {strategyName}");
        Console.WriteLine($"Семестров: {results.Count} (seed {firstSeed} … {lastSeed})");
        Console.WriteLine("Среднее удовольствие за семестр: " + averagePleasure.ToString("0.00"));
        Console.WriteLine("Среднее удовольствие в день: " + averagePerDay.ToString("0.00"));
        Console.WriteLine($"Вылетов: {expelledCount} (" + expelledPercent.ToString("0.#") + "%)");
        Console.WriteLine($"Лучший / худший семестр: {best} / {worst}");
        Console.WriteLine("Время: " + elapsed.TotalSeconds.ToString("0.00") + " с");
    }
}
