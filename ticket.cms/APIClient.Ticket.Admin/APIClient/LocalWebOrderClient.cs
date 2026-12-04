using APIClient.Ticket.Admin.IAPIClient;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Json;
using System.Text.Json;

namespace APIClient.Ticket.Admin.APIClient;

public sealed class LocalWebOrderClient(HttpClient client) : ILocalWebOrderClient, IApiClient, IHttpClientConfigurable
{
    public void Configure(HttpClient target, IConfiguration configuration)
    {
        target.BaseAddress = new Uri(configuration["APIClient:TicketAPIsAdmin"] ?? throw new InvalidOperationException("Missing local Admin API URL."));
        target.Timeout = TimeSpan.FromSeconds(15);
    }
    public Task<(int Status, DataResponsive<JsonElement?> Result)> ListAsync(int page, CancellationToken cancellationToken)
        => SendAsync("v1.0/GetLocalWebOrders", page, cancellationToken);

    public Task<(int Status, DataResponsive<JsonElement?> Result)> CancellationRequestsAsync(int page, CancellationToken cancellationToken)
    {
        return SendAsync("v1.0/GetLocalWebCancellationRequests", page, cancellationToken);
    }

    public Task<(int Status, DataResponsive<JsonElement?> Result)> DecideCancellationAsync(LocalWebCancellationDecision request, CancellationToken cancellationToken)
    {
        return SendAsync("v1.0/DecideLocalWebCancellation", request, cancellationToken);
    }
    public Task<(int Status, DataResponsive<JsonElement?> Result)> ConfirmAsync(LocalWebOrderConfirmation request, CancellationToken cancellationToken)
        => SendAsync("v1.0/ConfirmLocalWebOrder", request, cancellationToken);
    public Task<(int Status, DataResponsive<JsonElement?> Result)> GateGrantsAsync(CancellationToken cancellationToken)
        => SendAsync("v1.0/GetLocalWebGateGrants", new { }, cancellationToken);
    public Task<(int Status, DataResponsive<JsonElement?> Result)> RevokeAsync(LocalWebTicketRevoke request, CancellationToken cancellationToken)
        => SendAsync("v1.0/RevokeLocalWebTicket", request, cancellationToken);
    public Task<(int Status, DataResponsive<JsonElement?> Result)> SetGateGrantAsync(LocalWebGateGrant request, CancellationToken cancellationToken)
        => SendAsync("v1.0/SetLocalWebGateGrant", request, cancellationToken);

    public Task<(int Status, DataResponsive<JsonElement?> Result)> VnpayAttemptAsync(Guid orderId, CancellationToken cancellationToken)
    {
        return SendAsync("v1.0/GetLocalWebVnpayAttempt", orderId, cancellationToken);
    }

    private async Task<(int Status, DataResponsive<JsonElement?> Result)> SendAsync<T>(string path, T request, CancellationToken cancellationToken)
    {
        // Existing helpers discard non-200 envelopes and may log bodies. Preserve
        // conflict/unknown outcomes and never log the order payload here.
        try
        {
            using var response = await client.PostAsJsonAsync(path, request, cancellationToken);
            if (!response.IsSuccessStatusCode && response.Content.Headers.ContentLength == 0)
                return ((int)response.StatusCode, new DataResponsive<JsonElement?> { ResponseCode = response.StatusCode == System.Net.HttpStatusCode.Unauthorized ? -8102 : -(int)response.StatusCode, Description = "Request denied." });
            var data = await response.Content.ReadFromJsonAsync<DataResponsive<JsonElement?>>(cancellationToken);
            if (data != null) return ((int)response.StatusCode, data);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception) { NLogLogger.LogWarning("Local web order HTTP dependency failed; payload omitted."); }
        return (503, new DataResponsive<JsonElement?>().returnData(EResponseCode.EXCEPTION));
    }
}
