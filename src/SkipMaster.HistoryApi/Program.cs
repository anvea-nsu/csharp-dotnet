using System.Collections.Concurrent;
using SkipMaster.Simulation;
using SkipMaster.Messaging;

namespace SkipMaster.HistoryApi;

public static class Program
{
    public static void Main(string[] args)
    {
        using WebApplication app = Build(args);
        app.Run();
    }

    public static WebApplication Build(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(args);
        builder.Services.AddSingleton<ConcurrentDictionary<Guid, SemesterQuestions>>();
        string brokerUri = builder.Configuration["RabbitMqUri"];
        bool useQueue = !string.IsNullOrWhiteSpace(brokerUri);
        if (useQueue)
        {
            string queueName = builder.Configuration.GetValue<string>("RabbitMqQueue", "skipmaster.lessons");
            builder.Services.AddSingleton(new LessonQueue(brokerUri, queueName));
            builder.Services.AddHostedService<LessonConsumer>();
        }
        WebApplication app = builder.Build();

        app.MapGet("/semesters/{id:guid}/days/{day:int}", ReadDay);
        app.MapGet("/semesters/{id:guid}/days/{day:int}/subjects/{subject:int}", ReadSubject);
        if (!useQueue)
        {
            app.MapPut("/semesters/{id:guid}/days/{day:int}/subjects/{subject:int}", Record);
        }
        return app;
    }

    private static async Task<IResult> ReadDay(Guid id, int day, bool? wait, ConcurrentDictionary<Guid, SemesterQuestions> semesters, CancellationToken token)
    {
        if (day < 0 || day > Semester.DefaultDayCount)
        {
            return Results.BadRequest();
        }
        if (day == 0)
        {
            return Results.Ok(new bool[Subjects.Count]);
        }
        if (wait == true)
        {
            if (!semesters.TryGetValue(id, out SemesterQuestions pending))
            {
                if (day != 1)
                {
                    return Results.NotFound();
                }
                pending = semesters.GetOrAdd(id, new SemesterQuestions());
            }
            return await pending.WaitForDayAsync(day, token);
        }
        if (!semesters.TryGetValue(id, out SemesterQuestions history))
        {
            return Results.NotFound();
        }
        return history.ReadDay(day);
    }

    private static IResult ReadSubject(Guid id, int day, int subject, ConcurrentDictionary<Guid, SemesterQuestions> semesters)
    {
        if (day < 0 || day > Semester.DefaultDayCount || subject < 0 || subject >= Subjects.Count)
        {
            return Results.BadRequest();
        }
        if (day == 0)
        {
            return Results.Ok(false);
        }
        if (!semesters.TryGetValue(id, out SemesterQuestions history))
        {
            return Results.NotFound();
        }
        return history.ReadSubject(day, subject);
    }

    private static IResult Record(Guid id, int day, int subject, bool asked, ConcurrentDictionary<Guid, SemesterQuestions> semesters)
    {
        if (day < 1 || day > Semester.DefaultDayCount || subject < 0 || subject >= Subjects.Count)
        {
            return Results.BadRequest();
        }
        if (!semesters.TryGetValue(id, out SemesterQuestions history))
        {
            if (day != 1)
            {
                return Results.Conflict();
            }
            history = semesters.GetOrAdd(id, new SemesterQuestions());
        }
        if (!history.Record(day, subject, asked))
        {
            return Results.Conflict();
        }
        return Results.NoContent();
    }
}
