using System.Collections.Concurrent;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;
using SkipMaster.Messaging;
using SkipMaster.Simulation;

namespace SkipMaster.HistoryApi;

internal class LessonConsumer : BackgroundService
{
    private readonly LessonQueue _queue;
    private readonly ConcurrentDictionary<Guid, SemesterQuestions> _semesters;
    private readonly ILogger<LessonConsumer> _log;

    public LessonConsumer(LessonQueue queue, ConcurrentDictionary<Guid, SemesterQuestions> semesters, ILogger<LessonConsumer> log)
    {
        _queue = queue;
        _semesters = semesters;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is RabbitMQClientException || ex is IOException || ex is TimeoutException)
            {
                _log.LogWarning(ex, "Соединение с очередью прервано.");
            }
            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }
    }

    private async Task ConsumeAsync(CancellationToken token)
    {
        await using IConnection connection = await _queue.ConnectAsync(token);
        await using IChannel channel = await _queue.OpenChannelAsync(connection, false, token);
        await channel.BasicQosAsync(0, 16, false, token);
        TaskCompletionSource disconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        channel.ChannelShutdownAsync += (sender, reason) =>
        {
            disconnected.TrySetResult();
            return Task.CompletedTask;
        };
        AsyncEventingBasicConsumer consumer = new AsyncEventingBasicConsumer(channel);
        consumer.UnregisteredAsync += (sender, args) =>
        {
            disconnected.TrySetResult();
            return Task.CompletedTask;
        };
        consumer.ReceivedAsync += async (sender, delivery) =>
        {
            if (Record(delivery.Body))
            {
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, token);
            }
            else
            {
                _log.LogWarning("Отклонено некорректное или противоречивое сообщение {Tag}.", delivery.DeliveryTag);
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false, token);
            }
        };
        await channel.BasicConsumeAsync(_queue.Name, autoAck: false, consumer, token);
        await disconnected.Task.WaitAsync(token);
    }

    private bool Record(ReadOnlyMemory<byte> body)
    {
        LessonMessage message;
        try
        {
            message = JsonSerializer.Deserialize<LessonMessage>(body.Span);
        }
        catch (JsonException)
        {
            return false;
        }
        if (message == null || message.Day < 1 || message.Day > Semester.DefaultDayCount ||
            message.Subject < 0 || message.Subject >= Subjects.Count)
        {
            return false;
        }
        if (!_semesters.TryGetValue(message.SemesterId, out SemesterQuestions history))
        {
            if (message.Day != 1)
            {
                return false;
            }
            history = _semesters.GetOrAdd(message.SemesterId, new SemesterQuestions());
        }
        return history.Record(message.Day, message.Subject, message.Asked);
    }
}
