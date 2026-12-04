using System;

namespace DataAccess.Ticket.DTO
{
    // --- REQUEST MODELS (Inputs for DAO) ---

    public class TicketGetItemsForSaleRequest
    {
        public long ScheduleId { get; set; }
    }

    public class TicketGetScheduleDetailRequest
    {
        public int ScheduleId { get; set; }
    }

    public class TicketGetShowSeatMapRequest
    {
        public int ScheduleId { get; set; }
    }

    // --- RESPONSE MODELS (DTOs from Database) ---

    public class TicketShowSeatMapItemDto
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

    public class TicketScheduleItemPriceDto
    {
        public string SeatType { get; set; }
        public long OriginalPrice { get; set; }
        public string Color { get; set; }
        public int? ItemID { get; set; }
        public long BasePrice { get; set; }
        public decimal DynamicPrice { get; set; }
        public int? AppliedRuleId { get; set; }
    }

    public class TicketScheduleDetailDto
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

    public class TicketGetShowSchedulesRequest
    {
        public int ShowID { get; set; }
    }

    public class TicketShowSchedulesDto : BaseActionResponse
    {
        public int ShowID { get; set; }
        public string ShowName { get; set; }
        public string Description { get; set; }
        public string ShortDescription { get; set; }
        public int? Duration { get; set; }
        public string PosterUrl { get; set; }
        public string AvatarUrl { get; set; }
        public string TrailerUrl { get; set; }
        public string Director { get; set; }
        public string Performers { get; set; }
        public string Status { get; set; }
        public DateTime? ExpectedStartDate { get; set; }
        public DateTime? ExpectedEndDate { get; set; }
        public string SchedulesJson { get; set; }
    }

    public class TicketGetCheckoutSeatPricesRequest
    {
        public int ScheduleId { get; set; }
        public string SeatIdJson { get; set; }
        public int? PartnerId { get; set; }
    }

    public class TicketGetCheckoutSeatPricesResponse : BaseActionResponse
    {
        public int? AppliedRuleId { get; set; }
        public long? SubtotalAmount { get; set; }
        public long? DiscountAmount { get; set; }
        public long? TotalAmount { get; set; }
        public int? SeatCount { get; set; }
    }

    // --- ORDER RELATED DTOs ---

    public class TicketOrderCreateAndCheckoutRequest
    {
        public int ScheduleId { get; set; }
        public long? CustomerID { get; set; }
        public int? PartnerId { get; set; }
        public string SeatJson { get; set; }
        public string ItemJson { get; set; }
        public string BookingType { get; set; }
        public string PaymentMethod { get; set; }
        public string VoucherCode { get; set; }
        public bool? IsB2BHold { get; set; }
        public string PartnerNote { get; set; }
        public long TotalAmount { get; set; }
        public string BuyerName { get; set; }
        public string BuyerPhone { get; set; }
        public string BuyerEmail { get; set; }
        public string AffiliateCode { get; set; }
    }

    public class TicketOrderCreateAndCheckoutResponse : BaseActionResponse
    {
        public long? OutOrderID { get; set; }
        public long? OutTotalAmount { get; set; }
        public string OutPaymentCode { get; set; }
        public Guid? OutOrderToken { get; set; }
    }

    public class TicketOrderConfirmRequest
    {
        public long OrderID { get; set; }
    }

    public class TicketOrderGetByIdRequest
    {
        public long? OrderID { get; set; }
        public string PaymentCode { get; set; }
    }

    public class TicketOrderGetByIdResponse : BaseActionResponse
    {
        public long OrderID { get; set; }
        public string TransCode_Gateway { get; set; }
        public string PaymentCode { get; set; }
        public Guid OrderToken { get; set; }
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
        public string AffiliateCode { get; set; }
    }

    public class TicketOrderGetByTokenResponse : BaseActionResponse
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
        public int CustomerID { get; set; }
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

    public class TicketOrderAddFnBRequest
    {
        public long OrderID { get; set; }
        public string ItemsJson { get; set; }
    }

    public class TicketOrderPaymentUpdateRequest
    {
        public string PaymentCode { get; set; }
        public string TransCodeGateway { get; set; }
        public long Amount { get; set; }
        /// <summary>
        /// 'SUCCESS','FAILED','CANCELED','CANCELED_TIMEOUT','REFUNDED'
        /// </summary>
        public string GatewayStatus { get; set; }
        public string Reason { get; set; }
        public string ResponsePayload { get; set; }
        public string PaymentMethod { get; set; }
    }

    public class TicketAffiliateTrackClickRequest
    {
        public string AffiliateCode { get; set; }
        public int? ShowID { get; set; }
        public string IPAddress { get; set; }
        public string UserAgent { get; set; }
    }

    public class TicketAffiliateGenerateShortLinkRequest
    {
        public string TargetUrl { get; set; }
    }

    public class TicketAffiliateGenerateShortLinkResponse : BaseActionResponse
    {
        public string ShortCode { get; set; }
    }

    public class TicketAffiliateResolveShortLinkRequest
    {
        public string ShortCode { get; set; }
    }

    public class TicketAffiliateResolveShortLinkResponse : BaseActionResponse
    {
        public string TargetUrl { get; set; }
    }

    // --- VOUCHER & REFUND DTOs ---

    public class TicketCalculateVoucherRequest
    {
        public string VoucherCode { get; set; }
        public long Subtotal { get; set; }
        public long? CustomerID { get; set; }
    }

    public class TicketCalculateVoucherResponse : BaseActionResponse
    {
        public long? VoucherID { get; set; }
        public long DiscountAmount { get; set; }
    }

    public class TicketRequestRefundRequest
    {
        public long OrderID { get; set; }
        public long CustomerID { get; set; }
        public string Reason { get; set; }
    }

    public class TicketInfoDTO
    {
        public long TicketID { get; set; }
        public string QRCodeHash { get; set; }
        public string CheckInStatus { get; set; }
        public string CheckInTime { get; set; }
        public string CheckInBy { get; set; }
        public string GateCode { get; set; }
        public string RowName { get; set; }
        public string SeatNumber { get; set; }
        public string SeatLabel { get; set; }
        public string SeatTypeName { get; set; }
        public long BasePrice { get; set; }
        public long SeatDiscount { get; set; }
        public long FinalPrice { get; set; }
    }
}
