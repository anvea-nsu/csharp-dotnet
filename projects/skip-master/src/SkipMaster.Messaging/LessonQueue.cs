using RabbitMQ.Client;

namespace SkipMaster.Messaging;

public class LessonQueue
{
    private readonly ConnectionFactory _factory;

    public LessonQueue(string uri, string name)
    {
        Name = name;
        _factory = new ConnectionFactory
        {
            Uri = new Uri(uri),
            AutomaticRecoveryEnabled = false,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
        };
    }

    public string Name { get; }

    public Task<IConnection> ConnectAsync(CancellationToken token)
    {
        return _factory.CreateConnectionAsync(token);
    }

    public async Task<IChannel> OpenChannelAsync(IConnection connection, bool publisher, CancellationToken token)
    {
        CreateChannelOptions options = new CreateChannelOptions(publisher, publisher);
        IChannel channel = await connection.CreateChannelAsync(options, token);
        try
        {
            await channel.QueueDeclareAsync(Name, durable: true, exclusive: false, autoDelete: false, cancellationToken: token);
            return channel;
        }
        catch
        {
            await channel.DisposeAsync();
            throw;
        }
    }
}
