using APIs.HomePage.Helpers;
using Lib.Utils;
using Lib.Utils.Attributes;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Http.Diagnostics;
using Model.HomePage;
using Service.HomePage.IService;
using Service.HomePage.Service;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR.Client;
using DataAccess.Ticket.DTO;

namespace APIs.HomePage.Controllers
{
    [ApiController]
    [ApiVersion("1.0")]
    [Route("v{version:apiVersion}/[action]")]
    public class TicketController : ControllerBase
    {
        private readonly ITicketService _ticketService;

        public TicketController(ITicketService ticketService)
        {
            _ticketService = ticketService;
        }

        [HttpGet]
        public async Task<DataResponsive<List<TicketScheduleItemPriceData>>> GetItemsForSaleBySchedule([FromQuery] TicketGetItemsForSaleRequestData request)
        {
            return await _ticketService.GetItemsForSaleBySchedule(request);
        }

        [HttpGet]
        public async Task<DataResponsive<TicketScheduleDetailData>> GetScheduleDetailForSale([FromQuery] TicketGetScheduleDetailRequestData request)
        {
            return await _ticketService.GetScheduleDetailForSale(request);
        }

        [HttpGet]
        public async Task<TicketShowSeatMapResponseData> GetShowSeatMap([FromQuery] TicketGetShowSeatMapRequestData request)
        {
            return await _ticketService.GetShowSeatMap(request);
        }

        [HttpGet]
        public async Task<DataResponsive<List<TicketShowSchedulesData>>> GetShowSchedules([FromQuery] TicketGetShowSchedulesRequestData request)
        {
            return await _ticketService.GetShowSchedules(request);
        }
        /// <summary>
        /// Tính toán tiền giảm giá Voucher B2C. 
        /// Sử dụng kỹ thuật lock chặn Flash-sale Overbooking. Trả chiết khấu DiscountAmount dựa vào Subtotal.
        /// </summary>
        /// <param name="request">Mã truy vấn thông số Check Voucher.</param>
        /// <returns>Kết quả tính toán áp voucher cho FrontEnd giỏ hàng.</returns>
        [HttpPost]
        public async Task<DataResponsive<CalculateVoucherResponseData>> CalculateVoucher([FromBody] CalculateVoucherRequestData request)
        {
            return await _ticketService.CalculateVoucher(request);
        }

        /// <summary>
        /// Chức năng Post Customer User chủ động tạo Ticket Yêu cầu Hỗ trợ Xin Trả vé / Hoàn tiền. 
        /// Kiểm định cực gắt State: Đơn đã thanh toán, phải yêu cầu Refund trước 30 Phút giờ chiếu cửa Rạp Đóng, Vé Empty Status Tức Chưa Bị Checkin Scan, và F&B (Món phụ) cũng Chưa Redeem.
        /// Trạng thái invoice sẽ update PENDING_REFUND và khóa lock transaction an toàn.
        /// </summary>
        /// <param name="request">Req thông tin User và Text box message Reason Lý do Hoàn vé.</param>
        /// <returns>Status Execute Boolean OK or Reject Exception Message.</returns>
        [HttpPost]
        [Authorize]
        public async Task<DataResponsive<bool>> RequestRefund([FromBody] RequestRefundRequestData request)
        {
            return await _ticketService.RequestRefund(request);
        }

        [HttpPost]
        [LogParameter]
        public Task<DataResponsive> CheckOutOrderCallback([FromForm] CheckOutOrderCallbackRequestData requestData)
        {
            return Task.FromResult(new DataResponsive().returnData(EResponseCode.FAIL, "Callback thanh to?n c? ?? ng?ng."));
        }

        [HttpPost]
        public async Task<DataResponsive<CheckoutResponseData>> Checkout([FromBody] CheckoutRequestData request)
        {
            request.UserId = User.GetID();
            return await _ticketService.Checkout(request);
        }

        [HttpPost]
        public async Task<DataResponsive<bool>> TrackAffiliateClick([FromBody] AffiliateTrackClickRequestData request)
        {
            request.IPAddress = string.IsNullOrWhiteSpace(request.IPAddress)
                ? HttpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault()
                    ?? HttpContext.Connection.RemoteIpAddress?.ToString()
                    ?? string.Empty
                : request.IPAddress;
            request.UserAgent = string.IsNullOrWhiteSpace(request.UserAgent)
                ? HttpContext.Request.Headers.UserAgent.ToString()
                : request.UserAgent;

            return await _ticketService.TrackAffiliateClick(request);
        }

        [HttpPost]
        public async Task<DataResponsive<AffiliateResolveShortLinkResponseData>> ResolveAffiliateShortLink([FromBody] AffiliateResolveShortLinkRequestData request)
        {
            return await _ticketService.ResolveAffiliateShortLink(request);
        }

        /// <summary>
        /// API nội bộ cho SignalR Hub gọi khi người dùng đóng popup thanh toán hoặc treo đơn quá 10 phút.
        /// Cập nhật trạng thái đơn hàng sang FAILED để nhả ghế.
        /// </summary>
        [HttpPost]
        public async Task<DataResponsive> CancelOrderPayment([FromBody] CancelOrderPaymentRequestData request)
        {
            return await _ticketService.CancelOrderPayment(request);
        }
    }
}
