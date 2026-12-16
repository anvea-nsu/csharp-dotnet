using System.Net;
using SkipMaster.Messaging;
using RabbitMQ.Client.Exceptions;
using SkipMaster.ContestApi;
using SkipMaster.Simulation;

namespace SkipMaster.TeacherApi;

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
        if (!Enum.TryParse(builder.Configuration["Subject"], true, out Subject subject) || !Enum.IsDefined(subject))
        {
            throw new ArgumentException("Задайте Subject для этого преподавателя.");
        }
        long seed = builder.Configuration.GetValue<long>("Seed", 42);
        string historyUrl = builder.Configuration.GetValue<string>("HistoryUrl", "http://localhost:5210");
        builder.Services.AddSingleton<HttpClient>(services => new HttpClient { BaseAddress = new Uri(historyUrl) });
        string brokerUri = builder.Configuration["RabbitMqUri"];
        if (!string.IsNullOrWhiteSpace(brokerUri))
        {
            string queueName = builder.Configuration.GetValue<string>("RabbitMqQueue", "skipmaster.lessons");
            builder.Services.AddSingleton(new LessonQueue(brokerUri, queueName));
            builder.Services.AddSingleton<LessonPublisher>();
        }
        SemesterRandom random = new SemesterRandom(seed);
        TeacherRule rule = RuleGenerator.Generate(random.CreateForRules())[(int)subject];

        WebApplication app = builder.Build();
        LessonPublisher publisher = app.Services.GetService<LessonPublisher>();
        string route = "/subjects/" + (int)subject;
        app.MapPut(route + "/semesters/{id:guid}/days/{day:int}", async (Guid id, int day, bool attended, HttpClient history, CancellationToken token) =>
        {
            if (day < 1 || day > Semester.DefaultDayCount)
            {
                return Results.BadRequest();
            }
            HttpQuestionHistory questions = new HttpQuestionHistory(history, id, token, publisher);
            Teacher teacher = new Teacher(subject, rule, questions, random);
            try
            {
                return Results.Ok(await teacher.HoldLessonAsync(day, attended));
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Conflict || ex.StatusCode == HttpStatusCode.NotFound)
            {
                return Results.Conflict("История за предыдущий день ещё не готова или исход пары расходится с сохранённым.");
            }
            catch (Exception ex) when (ex is RabbitMQClientException || ex is IOException || ex is TimeoutException)
            {
                app.Logger.LogWarning(ex, "Брокер не подтвердил запись исхода пары.");
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.ServiceUnavailable)
            {
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
            catch (HttpRequestException)
            {
                return Results.StatusCode(StatusCodes.Status502BadGateway);
            }
        });
        return app;
    }
}
