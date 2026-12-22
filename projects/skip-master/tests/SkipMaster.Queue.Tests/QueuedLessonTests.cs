using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using RabbitMQ.Client;
using SkipMaster.Messaging;
using Testcontainers.RabbitMq;

namespace SkipMaster.Queue.Tests;

public class QueuedLessonTests
{
    private RabbitMqContainer _container;
    private string _uri;

    [OneTimeSetUp]
    public async Task StartBroker()
    {
        _uri = Environment.GetEnvironmentVariable("SKIPMASTER_TEST_RABBITMQ");
        if (string.IsNullOrWhiteSpace(_uri))
        {
            _container = new RabbitMqBuilder("rabbitmq:4-alpine").Build();
            await _container.StartAsync();
            _uri = _container.GetConnectionString();
        }
    }

    [OneTimeTearDown]
    public async Task StopBroker()
    {
        if (_container != null)
        {
            await _container.DisposeAsync();
        }
    }

    [Test]
    public async Task PublisherReturnsBeforeConsumptionAndYesterdayRequiresSixDistinctSubjects()
    {
        string listen = "http://127.0.0.1:0";
        string name = "skipmaster.test." + Guid.NewGuid().ToString("N");
        LessonQueue queue = new LessonQueue(_uri, name);
        await using IConnection connection = await queue.ConnectAsync(CancellationToken.None);
        await using IChannel channel = await queue.OpenChannelAsync(connection, true, CancellationToken.None);
        try
        {
            await using WebApplication directHistory = HistoryApi.Program.Build(new string[] { "--urls", listen });
            await directHistory.StartAsync();
            string address = directHistory.Urls.Single();
            await using WebApplication teacher = TeacherApi.Program.Build(new string[]
            {
                "--urls", listen, "--Subject", "Physics", "--HistoryUrl", address, "--RabbitMqUri", _uri, "--RabbitMqQueue", name
            });
            await teacher.StartAsync();
            using HttpClient teacherClient = new HttpClient { BaseAddress = new Uri(teacher.Urls.Single()) };
            Guid semester = Guid.NewGuid();
            string path = $"semesters/{semester}/days/1";
            string lesson = $"subjects/4/{path}?attended=false";
            using HttpResponseMessage response = await teacherClient.PutAsync(lesson, null);
            response.EnsureSuccessStatusCode();
            bool physics = await response.Content.ReadFromJsonAsync<bool>();
            using HttpResponseMessage retry = await teacherClient.PutAsync(lesson, null);
            retry.EnsureSuccessStatusCode();
            Assert.That(await channel.MessageCountAsync(name), Is.EqualTo(2));
            using HttpClient directClient = new HttpClient { BaseAddress = new Uri(address) };
            using HttpResponseMessage missing = await directClient.GetAsync(path);
            Assert.That(missing.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

            await using WebApplication history = HistoryApi.Program.Build(new string[]
            {
                "--urls", listen, "--RabbitMqUri", _uri, "--RabbitMqQueue", name
            });
            await history.StartAsync();
            using HttpClient historyClient = new HttpClient { BaseAddress = new Uri(history.Urls.Single()) };
            Task<bool[]> yesterday = historyClient.GetFromJsonAsync<bool[]>(path + "?wait=true");
            bool[] expected = { true, false, true, false, physics, true };
            for (int subject = 0; subject < 4; subject++)
            {
                await PublishAsync(channel, name, semester, subject, expected[subject]);
            }

            using CancellationTokenSource deadline = new CancellationTokenSource(TimeSpan.FromSeconds(4));
            while (true)
            {
                using HttpResponseMessage recorded = await historyClient.GetAsync(path + "/subjects/3", deadline.Token);
                if (recorded.IsSuccessStatusCode)
                {
                    break;
                }
                await Task.Delay(10, deadline.Token);
            }
            using HttpResponseMessage partial = await historyClient.GetAsync(path);
            Assert.That(partial.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(yesterday.IsCompleted, Is.False);

            await PublishAsync(channel, name, semester, 5, expected[5]);
            Assert.That(await yesterday, Is.EqualTo(expected));
        }
        finally
        {
            await channel.QueueDeleteAsync(name, ifUnused: false, ifEmpty: false);
        }
    }

    private static async Task PublishAsync(IChannel channel, string name, Guid semester, int subject, bool asked)
    {
        LessonMessage message = new LessonMessage { SemesterId = semester, Subject = subject, Day = 1, Asked = asked };
        await channel.BasicPublishAsync("", name, mandatory: true, new BasicProperties(), JsonSerializer.SerializeToUtf8Bytes(message));
    }
}
