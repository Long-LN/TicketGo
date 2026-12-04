using APIClient.TicketAPIs.HomePage.IAPIClient;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Model.HomePage;
using System.Text.Json;

namespace WEB.Ticket.Controllers;

public sealed class LocalVnpayController(IConfiguration configuration, IHostEnvironment environment) : Controller
{
    [HttpGet("thanh-toan/vnpay/return")]
    public IActionResult Return()
    {
        if (!Enabled)
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        // Browser query parameters are never used to confirm or locate another owner's order.
        return Redirect(User.Identity?.IsAuthenticated == true ? "/ve-cua-toi/local" : "/dang-nhap?returnUrl=%2Fve-cua-toi%2Flocal");
    }

    [HttpPost("dat-ve/local/orders/{orderId:guid}/vnpay/prepare")]
    public Task<IActionResult> Prepare(Guid orderId, [FromBody] LocalVnpayPrepareRequest? request, CancellationToken cancellationToken)
    {
        return ExecuteAsync(orderId, request, true, cancellationToken);
    }

    [HttpGet("dat-ve/local/orders/{orderId:guid}/vnpay")]
    public Task<IActionResult> Get(Guid orderId, CancellationToken cancellationToken)
    {
        return ExecuteAsync(orderId, null, false, cancellationToken);
    }

    private bool Enabled => configuration.GetValue<bool>("Ticket:Local:Enabled") && environment.IsDevelopment()
        && configuration.GetValue<bool>("Ticket:Local:SeatHoldsEnabled") && configuration.GetValue<bool>("Ticket:Local:VnpayOfflineEnabled");

    private async Task<IActionResult> ExecuteAsync(Guid orderId, LocalVnpayPrepareRequest? request, bool create, CancellationToken cancellationToken)
    {
        if (!Enabled)
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (HttpContext.Items.ContainsKey("LocalCustomerSessionUnavailable"))
        {
            return StatusCode(503, new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
        if (User.Identity?.IsAuthenticated != true)
        {
            return Unauthorized(new DataResponsive().returnData(EResponseCode.ACCESSTOKEN_INVALID));
        }
        if (create)
        {
            try
            {
                await HttpContext.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(HttpContext);
            }
            catch (AntiforgeryValidationException)
            {
                return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
            }
        }
        if (!ModelState.IsValid || (create && request == null))
        {
            return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        UserAuthenticateInfo? account;
        try
        {
            account = JsonSerializer.Deserialize<UserAuthenticateInfo>(User.FindFirst("UserData")?.Value ?? "null");
        }
        catch (JsonException)
        {
            return Unauthorized();
        }
        if (string.IsNullOrEmpty(account?.ShortAccessToken))
        {
            return Unauthorized();
        }
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalBookingClient>().VnpayAttemptAsync(orderId, request, account.ShortAccessToken, cancellationToken);
        return StatusCode(result.StatusCode, result.Result);
    }
}
