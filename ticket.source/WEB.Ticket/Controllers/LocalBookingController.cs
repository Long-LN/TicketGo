using APIClient.TicketAPIs.HomePage.IAPIClient;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Model.HomePage;
using System.Text.Json;
using WEB.Ticket.Hubs;

namespace WEB.Ticket.Controllers;

[Route("dat-ve/local")]
public sealed class LocalBookingController : Controller
{
    private readonly IConfiguration configuration;
    private readonly IHostEnvironment environment;

    public LocalBookingController(IConfiguration configuration, IHostEnvironment environment)
    {
        this.configuration = configuration;
        this.environment = environment;
    }

    [HttpGet("schedules")]
    public async Task<IActionResult> Schedules(int showId, CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("Ticket:Local:Enabled") || !environment.IsDevelopment() || !configuration.GetValue<bool>("Ticket:Local:SeatHoldsEnabled"))
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "no-store";
        var response = await HttpContext.RequestServices.GetRequiredService<ILocalBookingClient>().SchedulesAsync(showId, cancellationToken);
        return StatusCode(response.StatusCode, response.Result);
    }

    [HttpGet("snapshot")]
    public Task<IActionResult> Snapshot(int scheduleId, CancellationToken cancellationToken)
    {
        return ExecuteAsync(null, null, scheduleId, cancellationToken);
    }

    [HttpPost("selection")]
    public Task<IActionResult> Selection([FromBody] LocalBookingSelectionRequest? request, CancellationToken cancellationToken)
    {
        return ExecuteAsync(request, null, 0, cancellationToken);
    }

    [HttpPost("release")]
    public Task<IActionResult> Release([FromBody] LocalBookingReleaseRequest? request, CancellationToken cancellationToken)
    {
        return ExecuteAsync(null, request, 0, cancellationToken);
    }

    private async Task<IActionResult> ExecuteAsync(LocalBookingSelectionRequest? selection, LocalBookingReleaseRequest? release, int scheduleId, CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("Ticket:Local:Enabled") || !environment.IsDevelopment() || !configuration.GetValue<bool>("Ticket:Local:SeatHoldsEnabled"))
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "no-store";
        var isWrite = HttpMethods.IsPost(Request.Method);
        if (isWrite)
        {
            if (HttpContext.Items.ContainsKey("LocalCustomerSessionUnavailable"))
            {
                return StatusCode(503, new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
            if (User.Identity?.IsAuthenticated != true)
            {
                return Unauthorized(new DataResponsive().returnData(EResponseCode.ACCESSTOKEN_INVALID));
            }
            try
            {
                await HttpContext.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(HttpContext);
            }
            catch (AntiforgeryValidationException)
            {
                return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
            }
            if (!ModelState.IsValid || (selection == null && release == null))
            {
                return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
            }
        }
        UserAuthenticateInfo? account = null;
        if (User.Identity?.IsAuthenticated == true)
        {
            try
            {
                account = JsonSerializer.Deserialize<UserAuthenticateInfo>(User.FindFirst("UserData")?.Value ?? "null");
            }
            catch (JsonException)
            {
                return Unauthorized(new DataResponsive().returnData(EResponseCode.ACCESSTOKEN_INVALID));
            }
        }
        if (HttpContext.Items.ContainsKey("LocalCustomerSessionUnavailable"))
        {
            return StatusCode(503, new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
        if (isWrite && string.IsNullOrEmpty(account?.ShortAccessToken))
        {
            return Unauthorized(new DataResponsive().returnData(EResponseCode.ACCESSTOKEN_INVALID));
        }
        var client = HttpContext.RequestServices.GetRequiredService<ILocalBookingClient>();
        var response = selection != null
            ? await client.SelectionAsync(selection, account!.ShortAccessToken, cancellationToken)
            : release != null
                ? await client.ReleaseAsync(release, account!.ShortAccessToken, cancellationToken)
                : await client.SnapshotAsync(scheduleId, account?.ShortAccessToken, cancellationToken);
        if (isWrite && response.StatusCode == 200 && response.Result.Status)
        {
            // A notification carries no identity or seat ownership. Every listener reloads DB.
            try
            {
                await HttpContext.RequestServices.GetRequiredService<IHubContext<LocalSeatHub>>().Clients.All.SendAsync("SeatsChanged", cancellationToken);
            }
            catch (Exception)
            {
                NLogLogger.LogWarning("Local seat notification unavailable after commit; polling will reconcile.");
            }
        }
        return StatusCode(response.StatusCode, response.Result);
    }
}
