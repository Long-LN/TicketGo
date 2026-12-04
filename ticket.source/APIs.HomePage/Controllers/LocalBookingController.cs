using APIs.HomePage.Helpers;
using DataAccess.Ticket.DAO;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model.HomePage;
using Service.HomePage.IService;
using Service.HomePage.Service;
using System.Security.Claims;

namespace APIs.HomePage.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/local-booking")]
public sealed class LocalBookingController : ControllerBase
{
    private readonly IConfiguration configuration;
    private readonly IHostEnvironment environment;

    public LocalBookingController(IConfiguration configuration, IHostEnvironment environment)
    {
        this.configuration = configuration;
        this.environment = environment;
    }

    [HttpGet("schedules")]
    [AllowAnonymous]
    public async Task<IActionResult> Schedules(int showId, CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("Ticket:Local:Enabled") || !environment.IsDevelopment() || !configuration.GetValue<bool>("Ticket:Local:SeatHoldsEnabled"))
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "no-store";
        var response = await HttpContext.RequestServices.GetRequiredService<ILocalBookingService>().GetSchedulesAsync(showId, cancellationToken);
        return StatusCode(response.Status ? 200 : response.ResponseCode == EResponseCode.INPUT_EMPTY_OR_INVALID.Id ? 400 : 503, response);
    }

    [HttpGet("snapshot")]
    [AllowAnonymous]
    public Task<IActionResult> Snapshot(int scheduleId, CancellationToken cancellationToken)
    {
        return ExecuteAsync(LocalBookingOperation.Snapshot, scheduleId, null, Guid.Empty, Guid.Empty, 0, cancellationToken);
    }

    [HttpPost("selection")]
    [Authorize]
    public async Task<IActionResult> Selection(LocalBookingSelectionRequest? request, CancellationToken cancellationToken)
    {
        if (request == null || !ModelState.IsValid)
        {
            return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        return await ExecuteAsync(LocalBookingOperation.Selection, request.ScheduleId, request.SeatIds, Guid.Empty, request.RequestId, request.ExpectedRevision, cancellationToken);
    }

    [HttpPost("release")]
    [Authorize]
    public async Task<IActionResult> Release(LocalBookingReleaseRequest? request, CancellationToken cancellationToken)
    {
        if (request == null || !ModelState.IsValid)
        {
            return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        return await ExecuteAsync(LocalBookingOperation.Release, 0, null, request.HoldId, request.RequestId, request.ExpectedRevision, cancellationToken);
    }

    private async Task<IActionResult> ExecuteAsync(LocalBookingOperation operation, int scheduleId, int[]? seatIds, Guid holdId, Guid requestId, long expectedRevision, CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("Ticket:Local:Enabled") || !environment.IsDevelopment() || !configuration.GetValue<bool>("Ticket:Local:SeatHoldsEnabled"))
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "no-store";
        if (HttpContext.Items.ContainsKey("LocalCustomerSessionUnavailable"))
        {
            return StatusCode(503, new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
        if (Request.Headers.ContainsKey("Authorization") && User.Identity?.IsAuthenticated != true)
        {
            return Unauthorized(new DataResponsive().returnData(EResponseCode.ACCESSTOKEN_INVALID));
        }
        if (HttpContext.RequestServices.GetService<LocalSeatHoldWorker>()?.IsReady != true)
        {
            return StatusCode(503, new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);
        var sessionId = User.FindFirstValue(LocalCustomerAuthService.SessionClaim) ?? "";
        var service = HttpContext.RequestServices.GetRequiredService<ILocalBookingService>();
        var response = await service.ExecuteAsync(operation, userId, sessionId, scheduleId, seatIds, holdId, requestId, expectedRevision, cancellationToken);
        return StatusCode(response.HttpStatus, response.Result);
    }
}
