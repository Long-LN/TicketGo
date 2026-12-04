using APIClient.TicketAPIs.HomePage.IAPIClient;
using Identity.WebTicket;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs;


namespace WEB.Ticket.Controllers
{
    [Route("ve-cua-toi")]
    [Authorize]
    public class MyTicketController : Controller
    {
        private readonly IHomePageClient _homePageClient;

        public MyTicketController(IHomePageClient homePageClient)
        {
            _homePageClient = homePageClient;
        }

        [Route("")]
        public async Task<IActionResult> Index()
        {
            if (Lib.Utils.Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
                return Redirect("/ve-cua-toi/local");
            var userId = IdentityHelper.CurrentAccount.UserId;
            var response = await _homePageClient.GetMyOrders(new HomePageGetMyOrders
            {
                CustomerID = userId,
                PageIndex = 1,
                PageSize = 50,
                Status = null
            });

            if (response.ResponseCode > 0 && response.Data != null)
            {
                var validStatuses = new System.Collections.Generic.HashSet<string>(System.StringComparer.OrdinalIgnoreCase) { EPaymentStatus.SUCCESS.Id, EPaymentStatus.REFUNDED.Id, EPaymentStatus.SUSPECT.Id, EPaymentStatus.PENDING_REFUND.Id }; ViewBag.Orders = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Where(response.Data.Items, o => o.Status != null && validStatuses.Contains(o.Status)));
            }

            return View();
        }

        [Route("chi-tiet")]
        public async Task<IActionResult> Details(long orderId)
        {
            if (!string.Equals(Request.Headers["X-Requested-With"].ToString(), "XMLHttpRequest", System.StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction(nameof(Index), new { detail = orderId });
            }

            var userId = IdentityHelper.CurrentAccount.UserId;
            var responseDetailOrder = await _homePageClient.GetOrderById(new HomePageGetOrderById
            {
                OrderID = orderId
            });

            var response = await _homePageClient.GetTicketDetail(new HomePageGetTicketDetail
            {
                CustomerID = userId,
                OrderID = orderId
            });

            if (response.ResponseCode <= 0 || response.Data == null || response.Data.Count == 0 || responseDetailOrder.ResponseCode <= 0 || responseDetailOrder.Data == null)
            {
                return NotFound();
            }

            ViewBag.Order = responseDetailOrder.Data;
            ViewBag.TicketDetails = response.Data;
            return PartialView();
        }

        [Route("huy-ve")]
        public async Task<IActionResult> CancelTicket(long orderId)
        {
            if (!string.Equals(Request.Headers["X-Requested-With"].ToString(), "XMLHttpRequest", System.StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction(nameof(Index), new { cancel = orderId });
            }

            var userId = IdentityHelper.CurrentAccount.UserId;
            var response = await _homePageClient.GetTicketDetail(new HomePageGetTicketDetail
            {
                CustomerID = userId,
                OrderID = orderId
            });

            if (response.ResponseCode <= 0 || response.Data == null || response.Data.Count == 0)
            {
                return NotFound();
            }

            ViewBag.TicketDetails = response.Data;
            return PartialView();
        }

        [HttpPost]
        [Route("huy-ve")]
        public async Task<IActionResult> CancelTicket(long orderId, string reason)
        {
            if (Lib.Utils.Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                return Json(new { success = false, message = "Vui lòng nhập lý do hủy vé." });
            }

            var userId = IdentityHelper.CurrentAccount.UserId;
            var response = await _homePageClient.RequestRefund(new HomePageRequestRefund
            {
                OrderID = orderId,
                CustomerID = userId,
                Reason = reason.Trim()
            });

            if (response.ResponseCode > 0)
            {
                return Json(new { success = true, message = "Yêu cầu hủy vé thành công!" });
            }

            return Json(new { success = false, message = response.Description ?? "Có lỗi xảy ra, vui lòng thử lại sau." });
        }

        [Route("hoan-tien")]
        public IActionResult Refund()
        {
            return View();
        }
    }
}


