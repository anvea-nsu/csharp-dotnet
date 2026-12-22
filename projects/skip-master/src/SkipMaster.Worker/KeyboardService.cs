using Microsoft.Extensions.Hosting;

namespace SkipMaster.Worker;

public class KeyboardService : BackgroundService
{
    private readonly IHostApplicationLifetime _lifetime;

    public KeyboardService(IHostApplicationLifetime lifetime)
    {
        _lifetime = lifetime;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            if (Console.KeyAvailable)
            {
                Console.ReadKey(intercept: true);
                _lifetime.StopApplication();
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50), stoppingToken);
        }
    }
}
