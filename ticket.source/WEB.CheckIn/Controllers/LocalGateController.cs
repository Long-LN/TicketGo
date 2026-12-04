using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Model.AppCheckIn;
using System.Security.Cryptography;
using WEB.CheckIn.Services;

namespace WEB.CheckIn.Controllers;

[Route("local-gate")]
public sealed class LocalGateController(IConfiguration configuration, IHostEnvironment environment, IDataProtectionProvider protection) : Controller
{
    private const string CookieName = "Ticket.LocalStaffGate";
    private bool Enabled => configuration.GetValue<bool>("Ticket:Local:Enabled") && environment.IsDevelopment() && configuration.GetValue<bool>("Ticket:Local:GateEnabled");
    [HttpGet("")]
    public IActionResult Index()
    {
        if (!Enabled) return NotFound();
        Response.Headers.CacheControl = "no-store";
        return View("~/Views/CheckIn/LocalGate.cshtml");
    }
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LocalGateLogin? request, CancellationToken cancellationToken)
    {
        var gate = await CheckAsync(); if (gate != null) return gate;
        if (request == null) return BadRequest();
        var result = await HttpContext.RequestServices.GetRequiredService<LocalGateClient>().SendAsync("login", null, request, 0, 1, cancellationToken);
        if (result.Status != 200 || result.Result.ResponseCode <= 0) return StatusCode(result.Status, new DataResponsive().returnData(result.Result.ResponseCode, result.Result.Description));
        if (!result.Result.Data.HasValue) return StatusCode(503);
        var token = result.Result.Data.Value.GetProperty("AccessToken").GetString();
        var expiry = result.Result.Data.Value.GetProperty("ExpiresAtUtc").GetDateTimeOffset();
        if (string.IsNullOrEmpty(token)) return StatusCode(503);
        Response.Cookies.Append(CookieName, protection.CreateProtector("Ticket.LocalStaffGate.v1").Protect(token), new CookieOptions
        {
            HttpOnly = true, SameSite = SameSiteMode.Strict, Secure = Request.IsHttps, Path = "/local-gate", Expires = expiry, IsEssential = true
        });
        // Neither the opaque API bearer nor staff credentials reach browser JSON.
        return Json(new DataResponsive().returnData(EResponseCode.SUCCESS));
    }
    [HttpGet("schedules")]
    public Task<IActionResult> Schedules(CancellationToken cancellationToken) => Execute("schedules", null, 0, 1, cancellationToken);
    [HttpPost("validate")]
    public Task<IActionResult> Validate([FromBody] LocalGateScan? request, CancellationToken cancellationToken) => Execute("validate", request, 0, 1, cancellationToken);
    [HttpPost("confirm")]
    public Task<IActionResult> Confirm([FromBody] LocalGateScan? request, CancellationToken cancellationToken) => Execute("confirm", request, 0, 1, cancellationToken);
    [HttpPost("logout")]
    public Task<IActionResult> Logout(CancellationToken cancellationToken) => Execute("logout", new { }, 0, 1, cancellationToken);
    [HttpGet("history")]
    public Task<IActionResult> History(int scheduleId, int page = 1, string? keyword = null, CancellationToken cancellationToken = default) => Execute("history", null, scheduleId, page, cancellationToken, keyword);
    [HttpGet("profile")]
    public Task<IActionResult> Profile(CancellationToken cancellationToken) => Execute("profile", null, 0, 1, cancellationToken);
    [HttpGet("detail")]
    public Task<IActionResult> Detail(int scheduleId, long eventId, CancellationToken cancellationToken) => Execute("detail", null, scheduleId, 1, cancellationToken, eventId: eventId);
    [HttpGet("stats")]
    public Task<IActionResult> Stats(int scheduleId, CancellationToken cancellationToken) => Execute("stats", null, scheduleId, 1, cancellationToken);

    private async Task<IActionResult?> CheckAsync()
    {
        if (!Enabled) return NotFound();
        Response.Headers.CacheControl = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (HttpMethods.IsPost(Request.Method))
        {
            try { await HttpContext.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(HttpContext); }
            catch (AntiforgeryValidationException) { return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)); }
        }
        if (!ModelState.IsValid) return BadRequest();
        return null;
    }
    private async Task<IActionResult> Execute(string action, object? request, int scheduleId, int page, CancellationToken cancellationToken, string? keyword = null, long eventId = 0)
    {
        var gate = await CheckAsync(); if (gate != null) return gate;
        if (HttpMethods.IsPost(Request.Method) && request == null) return BadRequest();
        string? token = null;
        if (Request.Cookies.TryGetValue(CookieName, out var encrypted))
        {
            try { token = protection.CreateProtector("Ticket.LocalStaffGate.v1").Unprotect(encrypted); }
            catch (CryptographicException) { }
        }
        if (token == null) return Unauthorized();
        var result = await HttpContext.RequestServices.GetRequiredService<LocalGateClient>().SendAsync(action, token, request, scheduleId, page, cancellationToken, keyword, eventId);
        if (result.Status == 401 || (action == "logout" && result.Status == 200)) Response.Cookies.Delete(CookieName, new CookieOptions { Path = "/local-gate" });
        return StatusCode(result.Status, result.Result);
    }
}
