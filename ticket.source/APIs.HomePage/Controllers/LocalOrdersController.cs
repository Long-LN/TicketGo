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

[ApiController, ApiVersion("1.0"), Route("v{version:apiVersion}/local-orders"), Authorize]
public sealed class LocalOrdersController(IConfiguration configuration, IHostEnvironment environment) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(int page = 1, CancellationToken cancellationToken = default)
    {
        var gate = Check();
        if (gate != null) return gate;
        var response = await HttpContext.RequestServices.GetRequiredService<ILocalOrderService>().ListAsync(LocalUserId(), User.FindFirstValue(LocalCustomerAuthService.SessionClaim) ?? "", page, cancellationToken);
        return StatusCode(response.HttpStatus, response.Result);
    }

    [HttpGet("{orderId:guid}")]
    public Task<IActionResult> Get(Guid orderId, CancellationToken cancellationToken) => Execute(LocalOrderOperation.Get, new() { OrderId = orderId }, cancellationToken);

    [HttpGet("tickets")]
    public async Task<IActionResult> TicketOrders(int page = 1, string filter = "all", CancellationToken cancellationToken = default)
    {
        var gate = Check();
        if (gate != null)
        {
            return gate;
        }
        var response = await HttpContext.RequestServices.GetRequiredService<ILocalOrderService>()
            .TicketOrdersAsync(LocalUserId(), User.FindFirstValue(LocalCustomerAuthService.SessionClaim) ?? "", page, filter, cancellationToken);
        return StatusCode(response.HttpStatus, response.Result);
    }

    [HttpPost("request-cancellation")]
    public async Task<IActionResult> RequestCancellation(LocalOrderRequest? request, CancellationToken cancellationToken)
    {
        var gate = Check();
        if (gate != null)
        {
            return gate;
        }
        if (request == null)
        {
            return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        var response = await HttpContext.RequestServices.GetRequiredService<ILocalOrderService>()
            .RequestCancellationAsync(LocalUserId(), User.FindFirstValue(LocalCustomerAuthService.SessionClaim) ?? "", request, cancellationToken);
        return StatusCode(response.HttpStatus, response.Result);
    }

    [HttpGet("{orderId:guid}/vietqr")]
    public async Task<IActionResult> VietQr(Guid orderId, CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("Ticket:Local:SepayLiveEnabled")) return NotFound();
        var gate = Check();
        if (gate != null) return gate;
        var response = await HttpContext.RequestServices.GetRequiredService<LocalVietQrService>()
            .GetOwnAsync(LocalUserId(), User.FindFirstValue(LocalCustomerAuthService.SessionClaim) ?? "", orderId, cancellationToken);
        if (!SepayReady && response.Result.Data != null)
            response.Result.Data.PaymentPayload = null;
        return StatusCode(response.Status, response.Result);
    }

    [HttpPost]
    public Task<IActionResult> Create(LocalOrderRequest? request, CancellationToken cancellationToken) => Execute(LocalOrderOperation.Create, request, cancellationToken);

    [HttpPost("cancel")]
    public Task<IActionResult> Cancel(LocalOrderRequest? request, CancellationToken cancellationToken) => Execute(LocalOrderOperation.Cancel, request, cancellationToken);

    [HttpPost("voucher-preview")]
    public async Task<IActionResult> VoucherPreview(LocalOrderRequest? request, CancellationToken cancellationToken)
    {
        var gate = Check(); if (gate != null) return gate;
        if (!configuration.GetValue<bool>("Ticket:Local:VouchersEnabled")) return NotFound();
        if (request == null) return BadRequest();
        var response = await HttpContext.RequestServices.GetRequiredService<ILocalOrderService>().PreviewVoucherAsync(LocalUserId(),User.FindFirstValue(LocalCustomerAuthService.SessionClaim) ?? "",request,cancellationToken);
        return StatusCode(response.HttpStatus,response.Result);
    }

    private IActionResult? Check()
    {
        if (!configuration.GetValue<bool>("Ticket:Local:Enabled") || !environment.IsDevelopment() || !configuration.GetValue<bool>("Ticket:Local:SeatHoldsEnabled")) return NotFound();
        Response.Headers.CacheControl = "no-store";
        if (HttpContext.Items.ContainsKey("LocalCustomerSessionUnavailable") || HttpContext.RequestServices.GetService<LocalSeatHoldWorker>()?.IsReady != true)
            return StatusCode(503, new DataResponsive().returnData(EResponseCode.EXCEPTION));
        if (!ModelState.IsValid) return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        return null;
    }

    private async Task<IActionResult> Execute(LocalOrderOperation operation, LocalOrderRequest? request, CancellationToken cancellationToken)
    {
        var gate = Check();
        if (gate != null) return gate;
        if (request == null) return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        if (operation == LocalOrderOperation.Create && !SepayReady)
            return StatusCode(503, new DataResponsive().returnData(EResponseCode.EXCEPTION, "Kết nối SePay chưa sẵn sàng. Vui lòng thử lại."));
        var response = await HttpContext.RequestServices.GetRequiredService<ILocalOrderService>().ExecuteAsync(operation, LocalUserId(), User.FindFirstValue(LocalCustomerAuthService.SessionClaim) ?? "", request, cancellationToken);
        return StatusCode(response.HttpStatus, response.Result);
    }

    private int LocalUserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var value) ? value : 0;
    private bool SepayReady => HttpContext.RequestServices.GetService<LocalSepayLiveWorker>()?.IsReady == true;
}
