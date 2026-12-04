using APIClient.TicketAPIs.HomePage.IAPIClient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using WEB.Ticket.Helpers;

namespace WEB.Ticket.Controllers
{
    [Route("dat-ve")]
    public class BookTicketController : Controller
    {
        private readonly ITicketClient _ticketClient;
        private readonly IHomePageClient _homePageClient;
        private readonly IConfiguration configuration;

        public BookTicketController(ITicketClient ticketClient, IHomePageClient homePageClient, IConfiguration configuration)
        {
            _ticketClient = ticketClient;
            _homePageClient = homePageClient;
            this.configuration = configuration;
        }

        [Route("")]
        [Route("{slug}-{showId:int}", Name = "BookTicketShow")]
        public async Task<IActionResult> Index(string? slug = null, int step = 1, int showId = 0, int scheduleId = 0, string? af = null)
        {
            if (configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                Response.Headers.CacheControl = "no-store";
                ViewBag.ShowId = showId;
                ViewBag.ScheduleId = scheduleId;
                ViewBag.CheckoutStep = step;
                ViewBag.VouchersEnabled = configuration.GetValue<bool>("Ticket:Local:VouchersEnabled");
                ViewBag.SepayLiveEnabled = configuration.GetValue<bool>("Ticket:Local:SepayLiveEnabled");
                return View("LocalIndex");
            }
            var trackingCode = af;
            ViewData["CurrentStep"] = step;
            ViewBag.ShowId = showId;
            ViewBag.ScheduleId = scheduleId;
            ViewBag.AffiliateCode = trackingCode ?? string.Empty;
            ViewBag.BookingPath = showId > 0 ? Url.ShowBooking(slug, showId) : Url.Content("~/dat-ve");

            if (!string.IsNullOrWhiteSpace(trackingCode))
            {
                try
                {
                    await _ticketClient.TrackAffiliateClick(new APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.TicketAffiliateTrackClickRequest
                    {
                        AffiliateCode = trackingCode,
                        ShowID = showId > 0 ? showId : null,
                        IPAddress = HttpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault()
                            ?? HttpContext.Connection.RemoteIpAddress?.ToString()
                            ?? string.Empty,
                        UserAgent = HttpContext.Request.Headers.UserAgent.ToString()
                    });
                }
                catch
                {
                    // Tracking affiliate clicks must not block the customer booking flow.
                }
            }

            return View();
        }

        [Route("step-dat-ve")]
        public IActionResult GetStep(int step = 1, int showId = 0, int scheduleId = 0, string? af = null)
        {
            Console.WriteLine($"step: {step}, showId: {showId}, scheduleId: {scheduleId}");
            return step switch
            {
                1 => PartialView("_PickDate"),
                2 => PartialView("_PickSeat"),
                3 => PartialView("_Info"),
                4 => PartialView("_Payment"),
                _ => PartialView("_PickDate")
            };
        }

        [HttpGet]
        [Route("ket-qua-giao-dich")]
        public async Task<IActionResult> TransactionResult(string paymentCode)
        {
            if (configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                Response.Headers.CacheControl = "no-store";
                if (User.Identity?.IsAuthenticated != true)
                {
                    return Unauthorized();
                }
            }
            if (string.IsNullOrWhiteSpace(paymentCode))
            {
                return RedirectToAction("Index");
            }

            var response = await _homePageClient.GetOrderById(new APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.HomePageGetOrderById
            {
                PaymentCode = paymentCode
            });

            if (response.ResponseCode > 0 && response.Data != null)
            {
                return View(response.Data);
            }

            return RedirectToAction("Index");
        }

        [HttpGet("trang-thai-thanh-toan")]
        public async Task<IActionResult> PaymentStatus(string paymentCode)
        {
            if (configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                Response.Headers.CacheControl = "no-store";
                if (User.Identity?.IsAuthenticated != true)
                {
                    return Unauthorized();
                }
            }
            if (string.IsNullOrWhiteSpace(paymentCode))
            {
                return BadRequest();
            }

            var response = await _homePageClient.GetOrderById(new APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.HomePageGetOrderById
            {
                PaymentCode = paymentCode
            });

            if (response.ResponseCode <= 0 || response.Data == null)
            {
                return NotFound();
            }

            Response.Headers.CacheControl = "no-store";
            return Json(new { status = response.Data.Status });
        }

        [HttpGet("phien-het-han")]
        public IActionResult BookingExpired(int showId = 0, int scheduleId = 0)
        {
            ViewData["BookingExpired"] = true;
            ViewData["RetryBookingUrl"] = Url.Action("Index", "BookTicket", new { step = 2, showId, scheduleId });
            return View("TransactionResult");
        }

        [HttpGet]
        [Route("xu-ly-thanh-toan")]
        public IActionResult PaymentReturn()
        {
            // Có thể nhận thêm Query params từ cổng thanh toán như [FromQuery] string status, transactionId...
            // Tuy nhiên, nếu bạn chỉ muốn đơn giản là đóng popup, ta gọi render View sau:
            return View();
        }

        [HttpPost("ProcessCheckout")]
        public async Task<IActionResult> ProcessCheckout([FromBody] APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.TicketCheckoutRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.BuyerPhone))
            {
                return Json(new { ResponseCode = 0, Description = "Vui lòng nhập số điện thoại trước khi thanh toán." });
            }

            request.BuyerName = request.BuyerName?.Trim() ?? string.Empty;
            request.BuyerPhone = request.BuyerPhone.Trim();
            request.BuyerEmail = request.BuyerEmail?.Trim() ?? string.Empty;
            request.VoucherCode = request.VoucherCode?.Trim() ?? string.Empty;
            request.UserId = User?.Identity?.IsAuthenticated == true
                ? Identity.WebTicket.IdentityHelper.CurrentAccount.UserId
                : 0;

            // Chu thich: Email la thong tin bat buoc de nhan ve dien tu khi mua ve.
            if (string.IsNullOrWhiteSpace(request.BuyerEmail) || !Regex.IsMatch(request.BuyerEmail, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                return Json(new { ResponseCode = 0, Description = "Vui lòng nhập email hợp lệ trước khi thanh toán." });
            }

            request.ReturnURL = Identity.WebTicket.IdentityHelper.RootUrl + "dat-ve/xu-ly-thanh-toan";
            var res = await _ticketClient.Checkout(request);
            return Json(res);
        }

        [HttpPost("CalculateVoucher")]
        public async Task<IActionResult> CalculateVoucher([FromBody] APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.TicketCalculateVoucherRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.VoucherCode) || request.Subtotal <= 0)
            {
                return Json(new { ResponseCode = 0, Description = "Vui lòng nhập mã giảm giá hợp lệ." });
            }

            request.VoucherCode = request.VoucherCode.Trim();
            request.CustomerID = User?.Identity?.IsAuthenticated == true
                ? Identity.WebTicket.IdentityHelper.CurrentAccount.UserId
                : null;

            return Json(await _ticketClient.CalculateVoucher(request));
        }

        [HttpGet("GetShowSchedulesJson")]
        public async Task<IActionResult> GetShowSchedulesJson(int showId)
        {
            var req = new APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.TicketGetShowSchedulesRequest { ShowID = showId };
            var res = await _ticketClient.GetShowSchedules(req);
            return Json(res);
        }

        [HttpGet("GetScheduleDetailJson")]
        public async Task<IActionResult> GetScheduleDetailJson(int scheduleId)
        {
            var req1 = new APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.TicketGetScheduleDetailRequest { ScheduleId = scheduleId };
            var res1 = await _ticketClient.GetScheduleDetailForSale(req1);

            var req2 = new APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.TicketGetItemsForSaleRequest { ScheduleId = scheduleId };
            var res2 = await _ticketClient.GetItemsForSaleBySchedule(req2);

            return Json(new { detail = res1, items = res2 });
        }

        [HttpGet("GetShowSeatMapJson")]
        public async Task<IActionResult> GetShowSeatMapJson(int scheduleId)
        {
            var req = new APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.TicketGetShowSeatMapRequest { ScheduleId = scheduleId };
            var res = await _ticketClient.GetShowSeatMap(req);
            return Json(res);
        }
    }
}
