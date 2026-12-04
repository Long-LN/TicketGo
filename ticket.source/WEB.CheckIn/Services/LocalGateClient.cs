using Lib.Utils;
using Lib.Utils.Enum;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace WEB.CheckIn.Services;

public sealed class LocalGateClient(HttpClient client)
{
    public async Task<(int Status, DataResponsive<JsonElement?> Result)> SendAsync(string action, string? token, object? request, int scheduleId, int page, CancellationToken cancellationToken, string? keyword = null, long eventId = 0)
    {
        if (action is not ("login" or "logout" or "schedules" or "validate" or "confirm" or "history" or "stats" or "profile" or "detail")) throw new ArgumentOutOfRangeException(nameof(action));
        var isRead = action is "schedules" or "history" or "stats" or "profile" or "detail";
        var path = "v1.0/local-gate/" + action + (action is "history" or "stats" or "detail" ? "?scheduleId=" + scheduleId + "&page=" + page + "&keyword=" + Uri.EscapeDataString(keyword ?? "") + "&eventId=" + eventId : "");
        using var message = new HttpRequestMessage(isRead ? HttpMethod.Get : HttpMethod.Post, path);
        if (!isRead) message.Content = JsonContent.Create(request ?? new { });
        if (!string.IsNullOrEmpty(token)) message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        try
        {
            using var response = await client.SendAsync(message, cancellationToken);
            if (!response.IsSuccessStatusCode && response.Content.Headers.ContentLength == 0)
                return ((int)response.StatusCode, new DataResponsive<JsonElement?> { ResponseCode = response.StatusCode == System.Net.HttpStatusCode.Unauthorized ? -8102 : -(int)response.StatusCode, Description = "Request denied." });
            var result = await response.Content.ReadFromJsonAsync<DataResponsive<JsonElement?>>(cancellationToken);
            if (result != null) return ((int)response.StatusCode, result);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception) { NLogLogger.LogWarning("Local gate HTTP dependency failed; credentials and QR omitted."); }
        return (503, new DataResponsive<JsonElement?>().returnData(EResponseCode.EXCEPTION));
    }
}
