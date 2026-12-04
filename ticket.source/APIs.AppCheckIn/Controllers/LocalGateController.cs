using APIs.AppCheckIn.Helpers;
using DataAccess.Ticket.DAO;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Mvc;
using Model.AppCheckIn;
using Service.AppCheckIn.Interfaces;

namespace APIs.AppCheckIn.Controllers;

[ApiController, ApiVersion("1.0"), Route("v{version:apiVersion}/local-gate")]
public sealed class LocalGateController(IConfiguration configuration, IHostEnvironment environment) : ControllerBase
{
    private bool Enabled => configuration.GetValue<bool>("Ticket:Local:Enabled") && environment.IsDevelopment() && configuration.GetValue<bool>("Ticket:Local:GateEnabled");
    [HttpPost("login")]
    public async Task<IActionResult> Login(LocalGateLogin? request, CancellationToken cancellationToken)
    {
        if (!Enabled) return NotFound();
        Response.Headers.CacheControl = "no-store";
        if (request == null || !ModelState.IsValid) return BadRequest();
        var limiter = HttpContext.RequestServices.GetRequiredService<LocalGateLoginLimiter>();
        var username = request.Username ?? "";
        var address = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!limiter.Allow(username, address))
            return StatusCode(429, new DataResponsive().returnData(EResponseCode.ACCESSTOKEN_INVALID));
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalGateService>().LoginAsync(request, cancellationToken);
        if (result.HttpStatus == 200 && result.Result.ResponseCode == 1) limiter.Succeeded(username, address);
        return StatusCode(result.HttpStatus, result.Result);
    }
    [HttpGet("schedules")]
    public Task<IActionResult> Schedules(CancellationToken cancellationToken) => Execute(LocalGateOperation.Schedules, new(), 1, cancellationToken);
    [HttpPost("validate")]
    public Task<IActionResult> Validate(LocalGateScan? request, CancellationToken cancellationToken) => Execute(LocalGateOperation.Validate, request, 1, cancellationToken);
    [HttpPost("confirm")]
    public Task<IActionResult> Confirm(LocalGateScan? request, CancellationToken cancellationToken) => Execute(LocalGateOperation.Confirm, request, 1, cancellationToken);
    [HttpPost("logout")]
    public Task<IActionResult> Logout(CancellationToken cancellationToken) => Execute(LocalGateOperation.Logout, new(), 1, cancellationToken);
    [HttpGet("history")]
    public Task<IActionResult> History(int scheduleId, int page = 1, string? keyword = null, CancellationToken cancellationToken = default) => Read("history", scheduleId, keyword, 0, page, cancellationToken);
    [HttpGet("profile")]
    public Task<IActionResult> Profile(CancellationToken cancellationToken) => Read("profile", 0, null, 0, 1, cancellationToken);
    [HttpGet("detail")]
    public Task<IActionResult> Detail(int scheduleId, long eventId, CancellationToken cancellationToken) => Read("detail", scheduleId, null, eventId, 1, cancellationToken);
    [HttpGet("stats")]
    public Task<IActionResult> Stats(int scheduleId, CancellationToken cancellationToken) => Execute(LocalGateOperation.Stats, new() { ScheduleId = scheduleId }, 1, cancellationToken);
    private async Task<IActionResult> Read(string operation, int scheduleId, string? keyword, long eventId, int page, CancellationToken cancellationToken)
    {
        if (!Enabled) return NotFound();
        Response.Headers.CacheControl = "no-store";
        if (!ModelState.IsValid) return BadRequest();
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.Ordinal)) return Unauthorized();
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalGateService>().ReadAsync(operation, header[7..], scheduleId, keyword, eventId, page, cancellationToken);
        return StatusCode(result.HttpStatus, result.Result);
    }

    private async Task<IActionResult> Execute(LocalGateOperation operation, LocalGateScan? request, int page, CancellationToken cancellationToken)
    {
        if (!Enabled) return NotFound();
        Response.Headers.CacheControl = "no-store";
        if (request == null || !ModelState.IsValid) return BadRequest();
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.Ordinal)) return Unauthorized();
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalGateService>().ExecuteAsync(operation, header[7..], request, page, cancellationToken);
        return StatusCode(result.HttpStatus, result.Result);
    }
}
