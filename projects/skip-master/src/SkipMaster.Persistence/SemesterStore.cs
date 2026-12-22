using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SkipMaster.ContestApi;
using SkipMaster.Simulation;
using SkipMaster.Strategies;

namespace SkipMaster.Persistence;

public class SemesterStore
{
    private readonly DbContextOptions<SemesterDatabase> _options;

    public SemesterStore(string connectionString)
    {
        _options = new DbContextOptionsBuilder<SemesterDatabase>().UseNpgsql(connectionString).Options;
    }

    public async Task InitializeAsync()
    {
        using SemesterDatabase db = new SemesterDatabase(_options);
        await db.Database.OpenConnectionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_lock(1936417645)");
        try
        {
            await db.Database.EnsureCreatedAsync();
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_unlock(1936417645)");
        }
    }

    public async Task<StoredSemester> StartAsync(long seed, string strategyName)
    {
        Semester semester = new Semester(seed, StrategyCatalog.Create(strategyName));
        SemesterRow row = new SemesterRow
        {
            Id = Guid.NewGuid(),
            Seed = seed,
            Strategy = strategyName,
            DayLimit = Semester.DefaultDayCount
        };

        using SemesterDatabase db = new SemesterDatabase(_options);
        db.Semesters.Add(row);
        for (int i = 0; i < Subjects.Count; i++)
        {
            RuleRow rule = new RuleRow { SemesterId = row.Id, Subject = (Subject)i };
            rule.SetRule(semester.Rules[i]);
            db.Rules.Add(rule);
        }

        await db.SaveChangesAsync();
        return new StoredSemester(row.Id, seed, strategyName, semester);
    }

    public async Task SaveDayAsync(Guid id, DayResult day)
    {
        using SemesterDatabase db = new SemesterDatabase(_options);
        SemesterRow row = await db.Semesters.FindAsync(id);
        if (row == null || row.Expelled || row.DaysCompleted >= row.DayLimit || row.DaysCompleted + 1 != day.Day)
        {
            throw new InvalidOperationException("Нельзя сохранить этот день. Загрузите актуальный семестр.");
        }

        row.DaysCompleted = day.Day;
        row.Pleasure = day.PleasureAfterDay;
        row.Expelled = day.Expelled;
        db.Days.Add(new DayRow
        {
            SemesterId = id,
            Number = day.Day,
            Attended = day.Attended,
            Asked = day.Asked,
            Pleasure = day.PleasureAfterDay,
            Expelled = day.Expelled
        });
        await db.SaveChangesAsync();
    }

    public async Task<StoredSemester> ResumeAsync(Guid id)
    {
        using SemesterDatabase db = new SemesterDatabase(_options);
        using IDbContextTransaction snapshot = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        SemesterRow row = await db.Semesters.FindAsync(id);
        if (row == null)
        {
            throw new InvalidOperationException($"Семестр {id} не найден.");
        }
        if (row.Expelled || row.DaysCompleted >= row.DayLimit)
        {
            throw new InvalidOperationException($"Семестр {id} уже завершён.");
        }

        List<RuleRow> savedRules = await db.Rules.AsNoTracking().Where(rule => rule.SemesterId == id).ToListAsync();
        if (savedRules.Count != Subjects.Count)
        {
            throw new InvalidDataException("Сохранены не все правила преподавателей.");
        }
        TeacherRule[] rules = new TeacherRule[Subjects.Count];
        foreach (RuleRow rule in savedRules)
        {
            rules[(int)rule.Subject] = rule.ToRule();
        }

        Semester semester = new Semester(new SemesterRandom(row.Seed), StrategyCatalog.Create(row.Strategy), row.DayLimit, rules);
        List<DayRow> days = await db.Days.AsNoTracking().Where(day => day.SemesterId == id).OrderBy(day => day.Number).ToListAsync();
        foreach (DayRow day in days)
        {
            semester.RestoreDay(day.Number, day.Attended, day.Asked);
            if (semester.Progress.Pleasure != day.Pleasure || semester.Progress.Expelled != day.Expelled)
            {
                throw new InvalidDataException($"Прогресс за день {day.Number} расходится с историей.");
            }
        }
        if (semester.Progress.DaysCompleted != row.DaysCompleted || semester.Progress.Pleasure != row.Pleasure || semester.Progress.Expelled != row.Expelled)
        {
            throw new InvalidDataException("Сохранённый прогресс семестра расходится с историей.");
        }

        await snapshot.CommitAsync();
        return new StoredSemester(row.Id, row.Seed, row.Strategy, semester);
    }
}
