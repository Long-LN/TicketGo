using APIClient.TicketAPIs.HomePage.IAPIClient;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Model.HomePage;
using System.Text.Json;

namespace WEB.Ticket.Controllers;

public sealed class LocalOrdersController(IConfiguration configuration, IHostEnvironment environment) : Controller
{
    [HttpGet("ve-cua-toi/local")]
    [HttpGet("ve-cua-toi/local/{orderId:guid}")]
    public IActionResult Index(Guid? orderId)
    {
        if (!Enabled) return NotFound();
        Response.Headers.CacheControl = "no-store";
        if (User.Identity?.IsAuthenticated != true)
            return Redirect("/dang-nhap?returnUrl=" + Uri.EscapeDataString(Request.Path));
        if (orderId == null)
        {
            return View("~/Views/MyTicket/LocalTicketList.cshtml");
        }
        ViewBag.OrderId = orderId;
        ViewBag.SepayLiveEnabled = configuration.GetValue<bool>("Ticket:Local:SepayLiveEnabled");
        ViewBag.VnpayOfflineEnabled = configuration.GetValue<bool>("Ticket:Local:VnpayOfflineEnabled");
        ViewBag.VnpayAutoIssueEnabled = configuration.GetValue<bool>("Ticket:Local:VnpayOfflineEnabled")
            && configuration.GetValue<bool>("Ticket:Local:VnpayAutoIssueEnabled");
        return View("~/Views/MyTicket/LocalOrders.cshtml");
    }

    [HttpGet("dat-ve/local/orders")]
    public Task<IActionResult> List(int page = 1, CancellationToken cancellationToken = default) => Execute("list", null, page, cancellationToken);

    [HttpGet("dat-ve/local/orders/tickets")]
    public Task<IActionResult> TicketOrders(int page = 1, string filter = "all", CancellationToken cancellationToken = default)
    {
        return Execute("list", null, page, cancellationToken, filter);
    }

    [HttpPost("dat-ve/local/orders/request-cancellation")]
    public Task<IActionResult> RequestCancellation([FromBody] LocalOrderRequest? request, CancellationToken cancellationToken)
    {
        return Execute("request-cancellation", request, 1, cancellationToken);
    }

    [HttpGet("dat-ve/local/orders/{orderId:guid}")]
    public Task<IActionResult> Get(Guid orderId, CancellationToken cancellationToken) => Execute("get", new() { OrderId = orderId }, 1, cancellationToken);

    [HttpGet("dat-ve/local/orders/{orderId:guid}/vietqr")]
    public Task<IActionResult> VietQr(Guid orderId, CancellationToken cancellationToken)
        => Execute("vietqr", new() { OrderId = orderId }, 1, cancellationToken);

    [HttpPost("dat-ve/local/orders")]
    public Task<IActionResult> Create([FromBody] LocalOrderRequest? request, CancellationToken cancellationToken) => Execute("create", request, 1, cancellationToken);

    [HttpPost("dat-ve/local/orders/cancel")]
    public Task<IActionResult> Cancel([FromBody] LocalOrderRequest? request, CancellationToken cancellationToken) => Execute("cancel", request, 1, cancellationToken);

    [HttpPost("dat-ve/local/voucher-preview")]
    public Task<IActionResult> VoucherPreview([FromBody] LocalOrderRequest? request, CancellationToken cancellationToken) => Execute("voucher-preview", request, 1, cancellationToken);

    private bool Enabled => configuration.GetValue<bool>("Ticket:Local:Enabled") && environment.IsDevelopment() && configuration.GetValue<bool>("Ticket:Local:SeatHoldsEnabled");

    private async Task<IActionResult> Execute(string operation, LocalOrderRequest? request, int page, CancellationToken cancellationToken, string? ticketFilter = null)
    {
        if (!Enabled) return NotFound();
        if (operation == "vietqr" && !configuration.GetValue<bool>("Ticket:Local:SepayLiveEnabled")) return NotFound();
        if (operation == "voucher-preview" && !configuration.GetValue<bool>("Ticket:Local:VouchersEnabled")) return NotFound();
        Response.Headers.CacheControl = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (HttpContext.Items.ContainsKey("LocalCustomerSessionUnavailable")) return StatusCode(503, new DataResponsive().returnData(EResponseCode.EXCEPTION));
        if (User.Identity?.IsAuthenticated != true) return Unauthorized(new DataResponsive().returnData(EResponseCode.ACCESSTOKEN_INVALID));
        if (HttpMethods.IsPost(Request.Method))
        {
            try { await HttpContext.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(HttpContext); }
            catch (AntiforgeryValidationException) { return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)); }
        }
        if (!ModelState.IsValid || (operation != "list" && request == null)) return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        UserAuthenticateInfo? account;
        try { account = JsonSerializer.Deserialize<UserAuthenticateInfo>(User.FindFirst("UserData")?.Value ?? "null"); }
        catch (JsonException) { return Unauthorized(); }
        if (string.IsNullOrEmpty(account?.ShortAccessToken)) return Unauthorized();
        var client = HttpContext.RequestServices.GetRequiredService<ILocalBookingClient>();
        if (operation == "list")
        {
            var result = ticketFilter == null
                ? await client.OrdersAsync(page, account.ShortAccessToken, cancellationToken)
                : await client.TicketOrdersAsync(page, ticketFilter, account.ShortAccessToken, cancellationToken);
            return StatusCode(result.StatusCode, result.Result);
        }
        if (operation == "voucher-preview")
        {
            var quote = await client.VoucherPreviewAsync(request!, account.ShortAccessToken, cancellationToken);
            return StatusCode(quote.StatusCode, quote.Result);
        }
        if (operation == "vietqr")
        {
            var payment = await client.VietQrAttemptAsync(request!.OrderId, account.ShortAccessToken, cancellationToken);
            return StatusCode(payment.StatusCode, payment.Result);
        }
        var response = await client.OrderAsync(operation, request!, account.ShortAccessToken, cancellationToken);
        return StatusCode(response.StatusCode, response.Result);
    }
}
