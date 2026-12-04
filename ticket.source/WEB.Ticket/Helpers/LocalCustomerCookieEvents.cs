using APIClient.TicketAPIs.HomePage.IAPIClient;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Model.HomePage;
using System.Text.Json;

namespace WEB.Ticket.Helpers;

public sealed class LocalCustomerCookieEvents : CookieAuthenticationEvents
{
    private readonly ILocalCustomerClient client;

    public LocalCustomerCookieEvents(ILocalCustomerClient client)
    {
        this.client = client;
    }

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        UserAuthenticateInfo? account = null;
        try
        {
            account = JsonSerializer.Deserialize<UserAuthenticateInfo>(context.Principal?.FindFirst("UserData")?.Value ?? "null");
        }
        catch (JsonException)
        {
            // Reject malformed protected account data without logging it.
        }
        if (account != null && account.UserId > 0 && !string.IsNullOrEmpty(account.ShortAccessToken))
        {
            var result = await client.SessionAsync(account.ShortAccessToken, context.HttpContext.RequestAborted);
            if (result.StatusCode == 503)
            {
                context.HttpContext.Items["LocalCustomerSessionUnavailable"] = true;
            }
            if (result.StatusCode == 200 && result.Result.Status && result.Result.Data?.UserId == account.UserId)
            {
                context.HttpContext.Items[typeof(LocalCustomerProfile)] = result.Result.Data;
                context.HttpContext.Response.Headers.CacheControl = "no-store";
                return;
            }
        }
        context.RejectPrincipal();
        context.HttpContext.Session.Clear();
        await context.HttpContext.SignOutAsync("LoginAuthen");
    }
}
