using DataAccess.Ticket.DAO;

namespace APIs.Admin.Helpers;

// Separate local clock; never starts Hangfire, payment, refund or notification jobs.
public sealed class LocalScheduleClockService : BackgroundService
{
    private readonly IServiceScopeFactory scopeFactory;
    private readonly ILogger<LocalScheduleClockService> logger;

    public LocalScheduleClockService(IServiceScopeFactory scopeFactory, ILogger<LocalScheduleClockService> logger)
    {
        this.scopeFactory = scopeFactory;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        do
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var result = scope.ServiceProvider.GetRequiredService<IScheduleDAO>().AutoUpdateStatus();
                if (result.ResponseCode != 1)
                {
                    logger.LogError("Local schedule clock returned code {ResponseCode}.", result.ResponseCode);
                }
            }
            catch (Exception error)
            {
                logger.LogError("Local schedule clock failed with {ExceptionType}.", error.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
