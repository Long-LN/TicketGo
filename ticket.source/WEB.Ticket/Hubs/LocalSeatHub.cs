using APIClient.TicketAPIs.HomePage.IAPIClient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Model.HomePage;
using System.Text.Json;

namespace WEB.Ticket.Hubs;

[Authorize(AuthenticationSchemes = "LoginAuthen")]
public sealed class LocalSeatHub : Hub
{
    private readonly ILocalBookingClient client;

    public LocalSeatHub(ILocalBookingClient client)
    {
        this.client = client;
    }

    // Every invocation goes through the API's live JWT/session/DB validation.
    // Seat writes remain CSRF-protected HTTP operations, never RAM hub commands.
    public async Task<LocalBookingSnapshot> Snapshot(int scheduleId)
    {
        UserAuthenticateInfo? account;
        try
        {
            account = JsonSerializer.Deserialize<UserAuthenticateInfo>(Context.User?.FindFirst("UserData")?.Value ?? "null");
        }
        catch (JsonException)
        {
            Context.Abort();
            throw new HubException("Invalid session.");
        }
        if (account == null || string.IsNullOrEmpty(account.ShortAccessToken))
        {
            Context.Abort();
            throw new HubException("Invalid session.");
        }
        var result = await client.SnapshotAsync(scheduleId, account.ShortAccessToken, Context.ConnectionAborted);
        if (result.StatusCode != 200 || result.Result.Data == null)
        {
            if (result.StatusCode == 401)
            {
                Context.Abort();
            }
            throw new HubException("Snapshot unavailable; reload from the server.");
        }
        return result.Result.Data;
    }
}
