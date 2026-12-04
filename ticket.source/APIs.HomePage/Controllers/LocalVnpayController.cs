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

[ApiController, ApiVersion("1.0"), Route("v{version:apiVersion}")]
public sealed class LocalVnpayController(IConfiguration configuration, IHostEnvironment environment) : ControllerBase
{
    [Authorize, HttpPost("local-orders/{orderId:guid}/vnpay/prepare")]
    public Task<IActionResult> Prepare(Guid orderId, LocalVnpayPrepareRequest? request, CancellationToken cancellationToken)
    {
        return AttemptAsync(orderId, request, true, cancellationToken);
    }

    [Authorize, HttpGet("local-orders/{orderId:guid}/vnpay")]
    public Task<IActionResult> Get(Guid orderId, CancellationToken cancellationToken)
    {
        return AttemptAsync(orderId, null, false, cancellationToken);
    }

    [AllowAnonymous, HttpGet("local-vnpay/ipn")]
    public async Task<IActionResult> Ipn(CancellationToken cancellationToken)
    {
        if (!Enabled)
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalVnpayService>().ReceiveIpnAsync(Request.QueryString.Value ?? "", cancellationToken);
        return Ok(result);
    }

    private bool Enabled => configuration.GetValue<bool>("Ticket:Local:Enabled") && environment.IsDevelopment()
        && configuration.GetValue<bool>("Ticket:Local:SeatHoldsEnabled") && configuration.GetValue<bool>("Ticket:Local:VnpayOfflineEnabled");

    private async Task<IActionResult> AttemptAsync(Guid orderId, LocalVnpayPrepareRequest? request, bool create, CancellationToken cancellationToken)
    {
        if (!Enabled)
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (HttpContext.Items.ContainsKey("LocalCustomerSessionUnavailable") || HttpContext.RequestServices.GetService<LocalSeatHoldWorker>()?.IsReady != true)
        {
            return StatusCode(503, new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
        if (!ModelState.IsValid || (create && request == null))
        {
            return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        var userId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var identifier) ? identifier : 0;
        var response = await HttpContext.RequestServices.GetRequiredService<ILocalVnpayService>().AttemptAsync(userId,
            User.FindFirstValue(LocalCustomerAuthService.SessionClaim) ?? "", orderId, request, cancellationToken);
        return StatusCode(response.HttpStatus, response.Result);
    }
}
