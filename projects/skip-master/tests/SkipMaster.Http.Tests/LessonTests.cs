using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using SkipMaster.Simulation;

namespace SkipMaster.Http.Tests;

public class LessonTests
{
    private WebApplication _history;
    private WebApplication _teacher;
    private HttpClient _historyClient;
    private HttpClient _teacherClient;

    [OneTimeSetUp]
    public async Task StartServices()
    {
        string listen = "http://127.0.0.1:0";
        _history = HistoryApi.Program.Build(new string[] { "--urls", listen });
        await _history.StartAsync();
        Uri historyAddress = new Uri(_history.Urls.Single());
        _historyClient = new HttpClient { BaseAddress = historyAddress };
        _teacher = TeacherApi.Program.Build(new string[]
        {
            "--urls", listen, "--Subject", "Physics", "--Seed", "42", "--HistoryUrl", historyAddress.AbsoluteUri
        });
        await _teacher.StartAsync();
        _teacherClient = new HttpClient { BaseAddress = new Uri(_teacher.Urls.Single()) };
    }

    [OneTimeTearDown]
    public async Task StopServices()
    {
        if (_teacher != null)
        {
            await _teacher.DisposeAsync();
        }
        if (_history != null)
        {
            await _history.DisposeAsync();
        }
        _teacherClient?.Dispose();
        _historyClient?.Dispose();
    }

    [Test]
    public async Task RetriedLessonReturnsTheRecordedOutcomeAndCannotAdvanceThroughAnIncompleteDay()
    {
        string session = $"semesters/{Guid.NewGuid()}";
        string lesson = $"subjects/4/{session}/days/1?attended=false";
        using HttpResponseMessage first = await _teacherClient.PutAsync(lesson, null);
        first.EnsureSuccessStatusCode();
        bool asked = await first.Content.ReadFromJsonAsync<bool>();
        using HttpResponseMessage retry = await _teacherClient.PutAsync(lesson, null);
        retry.EnsureSuccessStatusCode();
        Assert.That(await retry.Content.ReadFromJsonAsync<bool>(), Is.EqualTo(asked));
        Assert.That(await _historyClient.GetFromJsonAsync<bool>($"{session}/days/1/subjects/4"), Is.EqualTo(asked));
        using HttpResponseMessage next = await _teacherClient.PutAsync($"subjects/4/{session}/days/2?attended=true", null);
        Assert.That(next.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task IncompleteDayTimesOutAndCanBeReadAfterTheRemainingLessonsArrive()
    {
        string day = $"semesters/{Guid.NewGuid()}/days/1";
        using HttpResponseMessage first = await _historyClient.PutAsync($"{day}/subjects/0?asked=true", null);
        first.EnsureSuccessStatusCode();
        using HttpResponseMessage timeout = await _historyClient.GetAsync(day + "?wait=true");
        Assert.That(timeout.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));

        for (int subject = 1; subject < Subjects.Count; subject++)
        {
            using HttpResponseMessage write = await _historyClient.PutAsync($"{day}/subjects/{subject}?asked=false", null);
            write.EnsureSuccessStatusCode();
        }
        bool[] expected = { true, false, false, false, false, false };
        Assert.That(await _historyClient.GetFromJsonAsync<bool[]>(day + "?wait=true"), Is.EqualTo(expected));
    }

    [Test]
    public async Task CompleteHistoryIsIsolatedBySemesterAndConflictingRewritesAreRejected()
    {
        string session = $"semesters/{Guid.NewGuid()}";
        bool[] asked = { true, false, true, false, false, true };
        Assert.That(await _historyClient.GetFromJsonAsync<bool[]>($"{session}/days/0"), Is.EqualTo(new bool[Subjects.Count]));
        for (int s = 0; s < Subjects.Count; s++)
        {
            using HttpResponseMessage write = await _historyClient.PutAsync($"{session}/days/1/subjects/{s}?asked={asked[s]}", null);
            write.EnsureSuccessStatusCode();
        }
        using HttpResponseMessage conflict = await _historyClient.PutAsync($"{session}/days/1/subjects/0?asked=false", null);
        Assert.That(conflict.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await _historyClient.GetFromJsonAsync<bool[]>($"{session}/days/1"), Is.EqualTo(asked));
        using HttpResponseMessage other = await _historyClient.GetAsync($"semesters/{Guid.NewGuid()}/days/1");
        Assert.That(other.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
