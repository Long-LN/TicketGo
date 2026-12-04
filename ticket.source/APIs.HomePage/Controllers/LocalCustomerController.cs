using APIs.HomePage.Helpers;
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
[Route("v{version:apiVersion}/local-customer")]
public sealed class LocalCustomerController : ControllerBase
{
    private readonly IConfiguration configuration;
    private readonly IHostEnvironment environment;

    public LocalCustomerController(IConfiguration configuration, IHostEnvironment environment)
    {
        this.configuration = configuration;
        this.environment = environment;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LocalCustomerLoginRequest request, CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("Ticket:Local:Enabled") || !environment.IsDevelopment())
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "no-store";
        var username = (request?.Username ?? "").Trim().ToLowerInvariant();
        if (username.StartsWith("+84", StringComparison.Ordinal))
        {
            username = "0" + username[3..];
        }
        // Use the TCP peer; never trust a supplied forwarded-IP header for the login budget.
        var key = HttpContext.Connection.RemoteIpAddress + "|" + username[..Math.Min(username.Length, 100)];
        var limiter = HttpContext.RequestServices.GetRequiredService<LocalCustomerLoginLimiter>();
        if (!limiter.TryEnter(key))
        {
            Response.Headers.RetryAfter = "900";
            return StatusCode(429, new DataResponsive().returnData(EResponseCode.FAIL, "Vui lòng thử đăng nhập lại sau 15 phút."));
        }
        var service = HttpContext.RequestServices.GetRequiredService<ILocalCustomerAuthService>();
        var result = await service.LoginAsync(request!, cancellationToken);
        if (result.Status)
        {
            limiter.Succeeded(key);
            return Ok(result);
        }
        return StatusCode(result.ResponseCode == EResponseCode.EXCEPTION.Id ? 503 : 401, result);
    }

    [HttpGet("session")]
    [Authorize]
    public async Task<IActionResult> Session(CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("Ticket:Local:Enabled") || !environment.IsDevelopment())
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "no-store";
        if (HttpContext.Items[typeof(LocalCustomerProfile)] is LocalCustomerProfile profile)
        {
            return Ok(new DataResponsive<LocalCustomerProfile>().returnData(profile, EResponseCode.SUCCESS));
        }
        return Unauthorized(new DataResponsive().returnData(EResponseCode.ACCESSTOKEN_INVALID));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("Ticket:Local:Enabled") || !environment.IsDevelopment())
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "no-store";
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);
        var service = HttpContext.RequestServices.GetRequiredService<ILocalCustomerAuthService>();
        var result = await service.LogoutAsync(userId, User.FindFirstValue(LocalCustomerAuthService.SessionClaim) ?? "", cancellationToken);
        return StatusCode(result.Status ? 200 : result.ResponseCode == EResponseCode.EXCEPTION.Id ? 503 : 401, result);
    }

    [HttpGet("profile")]
    [Authorize]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("Ticket:Local:Enabled") || !environment.IsDevelopment()) return NotFound();
        Response.Headers.CacheControl = "no-store";
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalCustomerAuthService>().GetProfileAsync(userId, User.FindFirstValue(LocalCustomerAuthService.SessionClaim) ?? "", cancellationToken);
        return StatusCode(result.Status ? 200 : result.ResponseCode == EResponseCode.EXCEPTION.Id ? 503 : 401, result);
    }

    [HttpPost("profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile(LocalCustomerProfileUpdate request, CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("Ticket:Local:Enabled") || !environment.IsDevelopment()) return NotFound();
        Response.Headers.CacheControl = "no-store";
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalCustomerAuthService>().UpdateProfileAsync(userId, User.FindFirstValue(LocalCustomerAuthService.SessionClaim) ?? "", request, cancellationToken);
        return StatusCode(result.Status ? 200 : result.ResponseCode == EResponseCode.ACCESSTOKEN_INVALID.Id ? 401 : result.ResponseCode == EResponseCode.EXCEPTION.Id ? 503 : result.ResponseCode == -409 ? 409 : 400, result);
    }

    [HttpPost("password")]
    [Authorize]
    public async Task<IActionResult> Password(LocalCustomerPasswordChange request, CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("Ticket:Local:Enabled") || !environment.IsDevelopment()) return NotFound();
        Response.Headers.CacheControl = "no-store";
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);
        var limiter = HttpContext.RequestServices.GetRequiredService<LocalCustomerLoginLimiter>();
        var key = "password|" + userId + "|" + HttpContext.Connection.RemoteIpAddress;
        if (!limiter.TryEnter(key)) { Response.Headers.RetryAfter = "900"; return StatusCode(429, new DataResponsive().returnData(EResponseCode.FAIL, "Vui lòng thử lại sau 15 phút.")); }
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalCustomerAuthService>().ChangePasswordAsync(userId, User.FindFirstValue(LocalCustomerAuthService.SessionClaim) ?? "", request, cancellationToken);
        if (result.Status) limiter.Succeeded(key);
        return StatusCode(result.Status ? 200 : result.ResponseCode == EResponseCode.ACCESSTOKEN_INVALID.Id ? 401 : result.ResponseCode == EResponseCode.EXCEPTION.Id ? 503 : 400, result);
    }
}
