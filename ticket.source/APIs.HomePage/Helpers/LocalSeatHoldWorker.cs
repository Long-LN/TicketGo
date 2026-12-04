using Service.HomePage.IService;

namespace APIs.HomePage.Helpers;

public sealed class LocalSeatHoldWorker : BackgroundService
{
    private readonly IServiceScopeFactory scopes;
    private readonly ILogger<LocalSeatHoldWorker> logger;
    private volatile bool isReady;

    public bool IsReady { get { return isReady; } }

    public LocalSeatHoldWorker(IServiceScopeFactory scopes, ILogger<LocalSeatHoldWorker> logger)
    {
        this.scopes = scopes;
        this.logger = logger;
    }

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        // Reconcile persisted holds before the host accepts any booking writes.
        using var scope = scopes.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ILocalBookingService>().ExpireAsync(cancellationToken);
        isReady = true;
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    using var scope = scopes.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<ILocalBookingService>().ExpireAsync(stoppingToken);
                    isReady = true;
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception)
                {
                    isReady = false;
                    logger.LogWarning("Local seat expiry dependency failed; payload omitted.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host shutdown owns cancellation.
        }
        finally
        {
            isReady = false;
        }
    }
}
