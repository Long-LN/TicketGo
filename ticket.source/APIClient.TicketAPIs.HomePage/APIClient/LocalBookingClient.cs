using APIClient.TicketAPIs.HomePage.IAPIClient;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.HomePage;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace APIClient.TicketAPIs.HomePage.APIClient;

public sealed class LocalBookingClient : ILocalBookingClient
{
    private readonly HttpClient client;

    public LocalBookingClient(HttpClient client)
    {
        this.client = client;
    }

    public async Task<(int StatusCode, DataResponsive<List<LocalBookingSchedule>> Result)> SchedulesAsync(int showId, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, "v1.0/local-booking/schedules?ShowId=" + showId);
        return await SendAsync<List<LocalBookingSchedule>>(message, null, cancellationToken);
    }

    public async Task<(int StatusCode, DataResponsive<LocalBookingSnapshot> Result)> SnapshotAsync(int scheduleId, string? token, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, "v1.0/local-booking/snapshot?ScheduleId=" + scheduleId);
        return await SendAsync<LocalBookingSnapshot>(message, token, cancellationToken);
    }

    public async Task<(int StatusCode, DataResponsive<LocalBookingSnapshot> Result)> SelectionAsync(LocalBookingSelectionRequest request, string token, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "v1.0/local-booking/selection") { Content = JsonContent.Create(request) };
        return await SendAsync<LocalBookingSnapshot>(message, token, cancellationToken);
    }

    public async Task<(int StatusCode, DataResponsive<LocalBookingSnapshot> Result)> ReleaseAsync(LocalBookingReleaseRequest request, string token, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "v1.0/local-booking/release") { Content = JsonContent.Create(request) };
        return await SendAsync<LocalBookingSnapshot>(message, token, cancellationToken);
    }

    public async Task<(int StatusCode, DataResponsive<LocalOrder> Result)> OrderAsync(string operation, LocalOrderRequest request, string token, CancellationToken cancellationToken)
    {
        var path = operation switch
        {
            "create" => "v1.0/local-orders",
            "cancel" => "v1.0/local-orders/cancel",
            "request-cancellation" => "v1.0/local-orders/request-cancellation",
            "get" => "v1.0/local-orders/" + request.OrderId.ToString("D"),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };
        using var message = new HttpRequestMessage(operation == "get" ? HttpMethod.Get : HttpMethod.Post, path);
        if (operation != "get") message.Content = JsonContent.Create(request);
        return await SendAsync<LocalOrder>(message, token, cancellationToken);
    }

    public async Task<(int StatusCode, DataResponsive<LocalVoucherPreview> Result)> VoucherPreviewAsync(LocalOrderRequest request, string token, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post,"v1.0/local-orders/voucher-preview") { Content = JsonContent.Create(request) };
        return await SendAsync<LocalVoucherPreview>(message,token,cancellationToken);
    }

    public async Task<(int StatusCode, DataResponsive<LocalOrderPage> Result)> OrdersAsync(int page, string token, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, "v1.0/local-orders?page=" + page);
        return await SendAsync<LocalOrderPage>(message, token, cancellationToken);
    }

    public async Task<(int StatusCode, DataResponsive<LocalOrderPage> Result)> TicketOrdersAsync(int page, string filter, string token, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, $"v1.0/local-orders/tickets?page={page}&filter={Uri.EscapeDataString(filter)}");
        return await SendAsync<LocalOrderPage>(message, token, cancellationToken);
    }

    public async Task<(int StatusCode, DataResponsive<LocalVnpayAttempt> Result)> VnpayAttemptAsync(Guid orderId, LocalVnpayPrepareRequest? request, string token, CancellationToken cancellationToken)
    {
        var path = "v1.0/local-orders/" + orderId.ToString("D") + "/vnpay" + (request == null ? "" : "/prepare");
        using var message = new HttpRequestMessage(request == null ? HttpMethod.Get : HttpMethod.Post, path);
        if (request != null)
        {
            message.Content = JsonContent.Create(request);
        }
        return await SendAsync<LocalVnpayAttempt>(message, token, cancellationToken);
    }

    public async Task<(int StatusCode, DataResponsive<LocalVietQrAttempt> Result)> VietQrAttemptAsync(Guid orderId, string token, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, $"v1.0/local-orders/{orderId:D}/vietqr");
        return await SendAsync<LocalVietQrAttempt>(message, token, cancellationToken);
    }

    private async Task<(int StatusCode, DataResponsive<T> Result)> SendAsync<T>(HttpRequestMessage message, string? token, CancellationToken cancellationToken)
    {
        // Legacy helpers discard non-200 envelopes and may log bodies. Preserve conflicts
        // and unknown outcomes here; the caller owns the idempotency key and any retry.
        if (!string.IsNullOrEmpty(token))
        {
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        try
        {
            using var response = await client.SendAsync(message, cancellationToken);
            var result = await response.Content.ReadFromJsonAsync<DataResponsive<T>>(cancellationToken);
            if (result != null)
            {
                return ((int)response.StatusCode, result);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            NLogLogger.LogWarning("Local booking HTTP dependency failed; payload omitted.");
        }
        return (503, new DataResponsive<T>().returnData(EResponseCode.EXCEPTION));
    }
}
