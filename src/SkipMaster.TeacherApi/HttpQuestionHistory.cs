using SkipMaster.ContestApi;
using SkipMaster.Messaging;
using SkipMaster.Simulation;

namespace SkipMaster.TeacherApi;

internal class HttpQuestionHistory : IQuestionHistory
{
    private readonly HttpClient _client;
    private readonly string _daysPath;
    private readonly CancellationToken _token;

    private readonly Guid _semesterId;
    private readonly LessonPublisher _publisher;

    public HttpQuestionHistory(HttpClient client, Guid semesterId, CancellationToken token, LessonPublisher publisher)
    {
        _semesterId = semesterId;
        _publisher = publisher;
        _client = client;
        _daysPath = $"semesters/{semesterId}/days";
        _token = token;
    }

    public async Task<bool[]> GetAskedOnDayAsync(int day)
    {
        string path = $"{_daysPath}/{day}";
        if (_publisher != null)
        {
            path += "?wait=true";
        }
        return await _client.GetFromJsonAsync<bool[]>(path, _token);
    }

    public async Task RecordAsync(int day, Subject subject, bool asked)
    {
        if (_publisher != null)
        {
            LessonMessage message = new LessonMessage { SemesterId = _semesterId, Day = day, Subject = (int)subject, Asked = asked };
            await _publisher.PublishAsync(message, _token);
            return;
        }
        string path = $"{_daysPath}/{day}/subjects/{(int)subject}?asked={asked}";
        using HttpResponseMessage response = await _client.PutAsync(path, null, _token);
        response.EnsureSuccessStatusCode();
    }
}
