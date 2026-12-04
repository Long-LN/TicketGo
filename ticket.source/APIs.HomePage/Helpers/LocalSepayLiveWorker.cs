using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using System.Globalization;

namespace APIs.HomePage.Helpers;

public sealed class LocalSepayLiveWorker(
    LocalSepayReadClient client,
    LocalSepayAccount account,
    IServiceScopeFactory scopes,
    ILogger<LocalSepayLiveWorker> logger) : BackgroundService
{
    private long lastHealthyUtcTicks;
    public bool IsReady => DateTime.UtcNow.Ticks - Interlocked.Read(ref lastHealthyUtcTicks) < TimeSpan.FromSeconds(45).Ticks;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var failures = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PollAsync(stoppingToken);
                if (Interlocked.Exchange(ref lastHealthyUtcTicks, DateTime.UtcNow.Ticks) == 0)
                    logger.LogInformation("Local SePay transaction lookup is ready.");
                failures = 0;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception)
            {
                Interlocked.Exchange(ref lastHealthyUtcTicks, 0);
                if (failures == 0)
                    logger.LogWarning("Local SePay lookup failed; response and credentials omitted.");
                failures = Math.Min(6, failures + 1);
            }

            await Task.Delay(failures == 0 ? TimeSpan.FromSeconds(5) : TimeSpan.FromSeconds(10 * failures), stoppingToken);
        }
    }

    private async Task PollAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var dao = scope.ServiceProvider.GetRequiredService<LocalVietQrDAOImpl>();
        var cursor = await dao.GetSepayCursorAsync(account, cancellationToken);
        var until = DateTimeOffset.UtcNow;
        var from = cursor.FirstOrderUtc == null
            ? until.AddMinutes(-15)
            : DateTimeOffset.Parse(cursor.FirstOrderUtc, CultureInfo.InvariantCulture).AddSeconds(-1);
        var previous = cursor.TransactionId;
        string? last = null;
        for (var page = 1; page <= 100; page++)
        {
            var result = await client.ReadAsync(account, previous, from, until, page, cancellationToken);
            foreach (var entry in result.Credits)
            {
                if (entry.TransferCode != null)
                    await dao.RecordSepayAsync(account, entry.TransferCode, entry.Id, entry.AmountVnd, entry.PaidAt.UtcDateTime, cancellationToken);
                last = entry.Id;
            }

            if (!result.HasMore)
            {
                if (last != null && last != previous)
                    await dao.SaveSepayCursorAsync(account, previous, last, cancellationToken);
                return;
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
        }
        throw new InvalidDataException("SePay result span exceeds the local page limit.");
    }
}
