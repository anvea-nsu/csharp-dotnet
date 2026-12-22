using System.Net.Http.Json;
using SkipMaster.ContestApi;
using SkipMaster.Simulation;

namespace SkipMaster.ConsoleApp;

internal class HttpTeacher : ITeacher
{
    private readonly HttpClient _client;
    private readonly Uri _subjectUrl;
    private readonly Guid _semesterId;

    public HttpTeacher(HttpClient client, Subject subject, Guid semesterId)
    {
        Subject = subject;
        _client = client;
        _semesterId = semesterId;
        string address = Environment.GetEnvironmentVariable("TeacherUrls__" + subject);
        if (string.IsNullOrEmpty(address))
        {
            address = $"http://localhost:{5211 + (int)subject}";
        }
        _subjectUrl = new Uri($"{address.TrimEnd('/')}/subjects/{(int)subject}/");
    }

    public Subject Subject { get; }

    public async Task<bool> HoldLessonAsync(int day, bool studentAttends)
    {
        Uri uri = new Uri(_subjectUrl, $"semesters/{_semesterId}/days/{day}?attended={studentAttends}");
        using HttpResponseMessage response = await _client.PutAsync(uri, null);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<bool>();
    }
}
