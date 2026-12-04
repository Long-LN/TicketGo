using APIs.Admin.Helpers;
using DataAccess.AdminAPI.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Service.Admin.IService;

namespace APIs.Admin.Controllers;

[ApiController, ApiVersion("1.0"), Route("v{version:apiVersion}/[action]")]
public sealed class LocalWebOrdersController(IConfiguration configuration, IHostEnvironment environment) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> GetLocalWebCancellationRequests([FromBody] int page, CancellationToken cancellationToken)
    {
        if (!Enabled)
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "no-store";
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderService>().CancellationRequestsAsync(page, cancellationToken);
        return StatusCode(result.HttpStatus, result.Result);
    }

    [HttpPost]
    public async Task<IActionResult> DecideLocalWebCancellation(LocalWebCancellationDecision? request, CancellationToken cancellationToken)
    {
        if (!Enabled)
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "no-store";
        if (request == null || !ModelState.IsValid)
        {
            return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        if (HttpContext.Items[LocalAdminAuthorizationFilter.UserItem] is not Users actor)
        {
            return Unauthorized();
        }
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderService>()
            .DecideCancellationAsync(request, actor.UserID, actor.Username, cancellationToken);
        return StatusCode(result.HttpStatus, result.Result);
    }

    [HttpPost]
    public async Task<IActionResult> GetLocalWebOrders([FromBody] int page, CancellationToken cancellationToken)
    {
        if (!Enabled) return NotFound();
        Response.Headers.CacheControl = "no-store";
        if (!ModelState.IsValid) return BadRequest();
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderService>().ListAsync(page, cancellationToken);
        return StatusCode(result.HttpStatus, result.Result);
    }
    [HttpPost]
    public async Task<IActionResult> ConfirmLocalWebOrder(LocalWebOrderConfirmRequest? request, CancellationToken cancellationToken)
    {
        if (!Enabled) return NotFound();
        Response.Headers.CacheControl = "no-store";
        if (request == null || !ModelState.IsValid) return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        if (HttpContext.Items[LocalAdminAuthorizationFilter.UserItem] is not Users actor) return Unauthorized();
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderService>().ConfirmAsync(request, actor.UserID, actor.Username, cancellationToken);
        return StatusCode(result.HttpStatus, result.Result);
    }
    [HttpPost]
    public async Task<IActionResult> GetLocalWebGateGrants(CancellationToken cancellationToken)
    {
        if (!Enabled) return NotFound();
        Response.Headers.CacheControl = "no-store";
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderService>().GateGrantsAsync(cancellationToken);
        return StatusCode(result.HttpStatus, result.Result);
    }
    [HttpPost]
    public async Task<IActionResult> SetLocalWebGateGrant(LocalWebGateGrantRequest? request, CancellationToken cancellationToken)
    {
        if (!Enabled) return NotFound();
        Response.Headers.CacheControl = "no-store";
        if (request == null || !ModelState.IsValid) return BadRequest();
        if (HttpContext.Items[LocalAdminAuthorizationFilter.UserItem] is not Users actor) return Unauthorized();
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderService>().SetGateGrantAsync(request, actor.UserID, actor.Username, cancellationToken);
        return StatusCode(result.HttpStatus, result.Result);
    }
    [HttpPost]
    public async Task<IActionResult> GetLocalWebVnpayAttempt([FromBody] Guid orderId, CancellationToken cancellationToken)
    {
        if (!Enabled || !configuration.GetValue<bool>("Ticket:Local:VnpayOfflineEnabled"))
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "no-store";
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }
        if (HttpContext.Items[LocalAdminAuthorizationFilter.UserItem] is not Users actor)
        {
            return Unauthorized();
        }
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderService>().VnpayAttemptAsync(orderId, actor.UserID, actor.Username, cancellationToken);
        return StatusCode(result.HttpStatus, result.Result);
    }

    private bool Enabled => configuration.GetValue<bool>("Ticket:Local:Enabled") && environment.IsDevelopment();

    [HttpPost]
    public async Task<IActionResult> RevokeLocalWebTicket(LocalWebTicketRevokeRequest? request, CancellationToken cancellationToken)
    {
        if (!Enabled) return NotFound();
        Response.Headers.CacheControl = "no-store";
        if (request == null || !ModelState.IsValid) return BadRequest();
        if (HttpContext.Items[LocalAdminAuthorizationFilter.UserItem] is not Users actor) return Unauthorized();
        var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderService>().RevokeAsync(request, actor.UserID, actor.Username, cancellationToken);
        return StatusCode(result.HttpStatus, result.Result);
    }
}
