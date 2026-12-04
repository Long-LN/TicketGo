using Lib.Utils;
using Lib.Utils.Models;
using System;
using System.Collections.Generic;

namespace Model.HomePage
{
    // --- REQUEST MODELS (API/Service Layer) ---

    public class TicketGetItemsForSaleRequestData
    {
        public long ScheduleId { get; set; }
    }

    public class TicketGetScheduleDetailRequestData
    {
        public int ScheduleId { get; set; }
    }

    public class TicketGetShowSeatMapRequestData
    {
        public int ScheduleId { get; set; }
    }

    public class TicketShowSeatMapResponseData : DataResponsive<List<TicketShowSeatMapItemData>>
    {
        public string BackgroundImageUrl { get; set; } = string.Empty;
    }

    public class TicketShowSeatMapItemData
    {
        public int SeatID { get; set; }
        public long ShowSeatID { get; set; }
        public string RowName { get; set; }
        public int SeatNumber { get; set; }
        public string SeatType { get; set; }
        public string Color { get; set; }
        public long CurrentPrice { get; set; }
        public string SeatStatus { get; set; }
        public string HtmlCssClass { get; set; }
        public int GridRow { get; set; }
        public int GridColumn { get; set; }
        public decimal Pos_X { get; set; }
        public decimal Pos_Y { get; set; }
        public decimal Width { get; set; }
        public decimal Height { get; set; }
    }

    // --- RESPONSE MODELS (API/Service Layer) ---

    public class TicketScheduleItemPriceData
    {
        public string SeatType { get; set; }
        public decimal BasePrice { get; set; }
        public decimal DynamicPrice { get; set; }
        public int? AppliedRuleId { get; set; }
        public string Color { get; set; }
    }

    public class TicketScheduleDetailData
    {
        public int ScheduleId { get; set; }
        public int ShowID { get; set; }
        public string ShowName { get; set; }
        public string Description { get; set; }
        public int? Duration { get; set; }
        public string PosterUrl { get; set; }
        public string AvatarUrl { get; set; }
        public int HallId { get; set; }
        public string HallName { get; set; }
        public int? VenueId { get; set; }
        public string? VenueName { get; set; }
        public string? VenueAddr { get; set; }
        public int Capacity { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string Status { get; set; }
        public DateTime? OpenSaleTime { get; set; }
        public DateTime? CloseSaleTime { get; set; }
        public int AvailableSeats { get; set; }
        public int SoldSeats { get; set; }
    }
    public class TicketGetShowSchedulesRequestData
    {
        public int ShowID { get; set; }
    }

    public class TicketShowSchedulesData
    {
        public int ScheduleId { get; set; }
        public int ShowID { get; set; }
        public string ShowName { get; set; }
        public string PosterUrl { get; set; }
        public string AvatarUrl { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public DateTime? OpenSaleTime { get; set; }
        public DateTime? CloseSaleTime { get; set; }
        public int AvailableSeats { get; set; }
        public long? MinPrice { get; set; }
        public int? Duration { get; set; }
    }

    /// <summary>
    /// Model Request API: Tính toán tiền giảm giá Voucher B2C.
    /// </summary>
    public class CalculateVoucherRequestData
    {
        /// <summary>
        /// Mã voucher khách hàng nhập.
        /// </summary>
        public string VoucherCode { get; set; }

        /// <summary>
        /// Tổng tiền vé tạm tính trước khi giảm giá.
        /// </summary>
        public long Subtotal { get; set; }

        /// <summary>
        /// ID của khách hàng B2C đang đăng nhập.
        /// </summary>
        public long? CustomerID { get; set; }
    }

    /// <summary>
    /// Model Response API kết quả Tính toán tiền giảm giá Voucher B2C.
    /// </summary>
    public class CalculateVoucherResponseData
    {
        /// <summary>
        /// ID của Voucher được ghi nhận nếu mã hợp lệ để thanh toán.
        /// </summary>
        public long? VoucherID { get; set; }

        /// <summary>
        /// Số tiền Khách được giảm giá dựa trên % và Capping cho Subtotal của đơn.
        /// </summary>
        public long DiscountAmount { get; set; }
    }

    /// <summary>
    /// Model Request API: Gửi thông điệp yêu cầu Refund trả lại đơn (Có điều kiện Timer SP check).
    /// </summary>
    public class RequestRefundRequestData
    {
        /// <summary>
        /// ID đơn mua vé cần hoàn tiền.
        /// </summary>
        public long OrderID { get; set; }

        /// <summary>
        /// ID chứng thực khách hàng gửi lệnh refund.
        /// </summary>
        public long CustomerID { get; set; }

        /// <summary>
        /// Lý do người mua chủ động nhập vào ô mô tả trả vé.
        /// </summary>
        public string Reason { get; set; }
    }

    public class OrderPaymentUpdateRequestData
    {
        public string PaymentCode { get; set; }
        public string TransCodeGateway { get; set; }
        public long Amount { get; set; }
        public string GatewayStatus { get; set; }
        public string ResponsePayload { get; set; }
        public string PaymentMethod { get; set; }
    }

    public class CancelOrderPaymentRequestData
    {
        public string PaymentCode { get; set; }
        public string Reason { get; set; }
        /// <summary>
        /// 1. Hủy do khách hàng đóng popup thanh toán (USER_CLOSED_POPUP), 2. Hủy do quá thời gian thanh toán (PAYMENT_TIMEOUT_10MIN), 3. Hủy do ngắt kết nối (CLIENT_DISCONNECTED)
        /// </summary>
        public int CancelledBy { get; set; }
    }

    public class CheckoutSeatModel
    {
        public int ShowSeatID { get; set; }
    }

    public class CheckoutItemModel
    {
        public int ItemID { get; set; }
        public int? VariantID { get; set; }
        public int Quantity { get; set; }
        public long Price { get; set; }
    }

    public class CheckoutRequestData
    {
        public int ScheduleId { get; set; }
        public long UserId { get; set; }
        public string ReturnURL { get; set; }
        public string BuyerName { get; set; }
        public string BuyerPhone { get; set; }
        public string BuyerEmail { get; set; }
        public string VoucherCode { get; set; }
        public string AffiliateCode { get; set; }
        public List<int> Seats { get; set; }
        public List<CheckoutItemModel> Items { get; set; }
    }

    public class AffiliateTrackClickRequestData
    {
        public string AffiliateCode { get; set; }
        public int? ShowID { get; set; }
        public string IPAddress { get; set; }
        public string UserAgent { get; set; }
    }

    public class AffiliateResolveShortLinkRequestData
    {
        public string ShortCode { get; set; }
    }

    public class AffiliateResolveShortLinkResponseData
    {
        public string TargetUrl { get; set; }
    }

    public class CheckoutResponseData
    {
        public long? OutOrderID { get; set; }
        public string OutPaymentCode { get; set; }
        public string RedirectURL { get; set; }
        public Guid? OutOrderToken { get; set; }
    }
    public class PartnerDebtPaymentUpdateRequestData
    {
        public string? PaymentCode { get; set; } = string.Empty;
        public string? TransCode_Gateway { get; set; } = string.Empty;
        public string? GatewayStatus { get; set; } = string.Empty;
        public string? PaymentMethod { get; set; } = string.Empty;
        public string? BankCode { get; set; } = string.Empty;
    }

    public class HomePageGetOrderByIdRequestData
    {
        public long? OrderID { get; set; }
        public string PaymentCode { get; set; }
    }

    public class HomePageOrderGetByIdModel
    {
        public long OrderID { get; set; }
        public string TransCode_Gateway { get; set; }
        public string PaymentCode { get; set; }
        public long? CustomerID { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public string CustomerEmail { get; set; }
        public int ScheduleId { get; set; }
        public int ShowID { get; set; }
        public string ShowName { get; set; }
        public string HallName { get; set; }
        public DateTime ScheduleTime { get; set; }
        public DateTime? ScheduleEndTime { get; set; }
        public DateTime? CheckInOpenTime { get; set; }
        public DateTime OrderTime { get; set; }
        public string PaymentMethod { get; set; }
        public int? PartnerId { get; set; }
        public string PartnerName { get; set; }
        public long SubtotalAmount { get; set; }
        public long DiscountAmount { get; set; }
        public long TotalAmount { get; set; }
        public string Status { get; set; }
        public DateTime? HoldExpiredAt { get; set; }
        public string Reason { get; set; }
        public string PartnerNote { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string TicketsJSON { get; set; }
        public string AffCode { get; set; }
    }

    /// <summary>
    /// Model Request API: Lấy full thông tin đơn hàng + danh sách vé chi tiết bằng OrderToken.
    /// </summary>
    public class HomePageGetOrderFullDetailRequestData
    {
        public Guid OrderToken { get; set; }
    }

    /// <summary>
    /// Model thông tin đơn hàng lấy bằng OrderToken.
    /// </summary>
    public class HomePageOrderByTokenModel
    {
        public long OrderID { get; set; }
        public string TransCode_Gateway { get; set; }
        public string PaymentCode { get; set; }
        public DateTime OrderTime { get; set; }
        public long TotalAmount { get; set; }
        public long DiscountAmount { get; set; }
        public long SubtotalAmount { get; set; }
        public string OrderStatus { get; set; }
        public string PaymentMethod { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public string CustomerEmail { get; set; }
        public string ShowName { get; set; }
        public string HallName { get; set; }
        public DateTime ScheduleTime { get; set; }
        public DateTime? ScheduleEndTime { get; set; }
        public int? TicketCount { get; set; }
        public DateTime? CheckInFromTime { get; set; }
        public DateTime? CheckInToTime { get; set; }
    }

    /// <summary>
    /// Model Response tổng hợp: Thông tin đơn hàng + danh sách vé chi tiết.
    /// </summary>
    public class HomePageOrderFullDetailModel
    {
        /// <summary>
        /// Thông tin đơn hàng.
        /// </summary>
        public HomePageOrderByTokenModel Order { get; set; }

        /// <summary>
        /// Danh sách vé chi tiết kèm QR code, trạng thái check-in.
        /// </summary>
        public List<HomePageTicketDetailModel> Tickets { get; set; }
    }

    //public class CheckOutOrderCallbackRequestData
    //{
    //    public int amount { get; set; }
    //    public string message { get; set; }
    //    public string payment_type { get; set; }
    //    public string reference_number { get; set; }
    //    public int status { get; set; }
    //    public long trans_ref_no { get; set; }
    //    public int website_id { get; set; }
    //    public string signature { get; set; }
    //}

    public class CheckOutOrderCallbackRequestData
    {
        public string data { get; set; }
        public string signature { get; set; }
    }
}
