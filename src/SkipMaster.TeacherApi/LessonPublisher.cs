using System.Text.Json;
using RabbitMQ.Client;
using SkipMaster.Messaging;

namespace SkipMaster.TeacherApi;

internal class LessonPublisher : IAsyncDisposable
{
    private readonly LessonQueue _queue;
    private readonly SemaphoreSlim _gate = new SemaphoreSlim(1);
    private IConnection _connection;
    private IChannel _channel;

    public LessonPublisher(LessonQueue queue)
    {
        _queue = queue;
    }

    public async Task PublishAsync(LessonMessage lesson, CancellationToken token)
    {
        await _gate.WaitAsync(token);
        try
        {
            if (_connection == null || !_connection.IsOpen || _channel == null || !_channel.IsOpen)
            {
                await CloseAsync();
                _connection = await _queue.ConnectAsync(token);
                _channel = await _queue.OpenChannelAsync(_connection, true, token);
            }

            BasicProperties properties = new BasicProperties { Persistent = true, ContentType = "application/json" };
            await _channel.BasicPublishAsync("", _queue.Name, mandatory: true, properties,
                JsonSerializer.SerializeToUtf8Bytes(lesson), token);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task CloseAsync()
    {
        if (_channel != null)
        {
            await _channel.DisposeAsync();
            _channel = null;
        }
        if (_connection != null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await CloseAsync();
        _gate.Dispose();
    }
}
