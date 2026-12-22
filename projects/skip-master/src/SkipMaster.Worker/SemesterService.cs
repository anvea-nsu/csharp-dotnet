using Microsoft.Extensions.Hosting;
using SkipMaster.Persistence;
using SkipMaster.Simulation;

namespace SkipMaster.Worker;

public class SemesterService : BackgroundService
{
    private readonly Semester _semester;
    private readonly WorkerSettings _settings;
    private readonly ProgressPrinter _printer;
    private readonly IHostApplicationLifetime _lifetime;

    private readonly SemesterStore _store;
    private readonly StoredSemester _saved;

    public SemesterService(Semester semester, WorkerSettings settings, ProgressPrinter printer, IHostApplicationLifetime lifetime,
        SemesterStore store = null, StoredSemester saved = null)
    {
        _store = store;
        _saved = saved;
        _semester = semester;
        _settings = settings;
        _printer = printer;
        _lifetime = lifetime;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _printer.PrintHeader();
        using PeriodicTimer timer = new PeriodicTimer(_settings.DayInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            DayResult day = _semester.PlayNextDay();
            if (_store != null)
            {
                try
                {
                    await _store.SaveDayAsync(_saved.Id, day);
                }
                catch
                {
                    Environment.ExitCode = 1;
                    throw;
                }
            }
            _printer.PrintDay(day, _semester.Progress);
            if (_semester.IsOver)
            {
                _lifetime.StopApplication();
                return;
            }
        }
    }
}
