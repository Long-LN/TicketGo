using System.Collections.Generic;

namespace Model.Admin
{
    public class TicketShowDropdownItemModel
    {
        public int ShowId { get; set; }
        public string ShowCode { get; set; }
        public string ShowName { get; set; }
        public string Status { get; set; }
    }

    public class TicketScheduleDropdownItemModel
    {
        public int ScheduleId { get; set; }
        public int ShowId { get; set; }
        public string ShowName { get; set; }
        public System.DateTime? StartTime { get; set; }
        public System.DateTime? EndTime { get; set; }
        public string Status { get; set; }
    }

    public class TicketStatusOptionModel
    {
        public string Value { get; set; }
        public string Text { get; set; }
    }

    public class TicketListItemModel
    {
        public long OrderId { get; set; }
        public int ShowId { get; set; }
        public int ScheduleId { get; set; }
        public System.DateTime? CreatedAt { get; set; }
        public System.DateTime? FinishedAt { get; set; }
        public string OrderCode { get; set; }
        public string TransactionCode { get; set; }
        public string PartnerCode { get; set; }
        public string ShowName { get; set; }
        public string ScheduleText { get; set; }
        public string CustomerType { get; set; }
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }
        public string CustomerPhone { get; set; }
        public string? AffiliateCode { get; set; }
        public string SeatNames { get; set; } = string.Empty;
        public int SeatCount { get; set; }
        public decimal SubtotalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal OrderAmount { get; set; }
        public decimal PaymentFee { get; set; }
        public decimal FinalAmount { get; set; }
        public string PaymentMethod { get; set; }
        public string Description { get; set; }
        public string OrderStatus { get; set; }
        public string TransactionStatus { get; set; }
        public string Reason { get; set; }
        public bool CanCancel { get; set; }
        public bool CanRefund { get; set; }
    }

    public class TicketDetailModel
    {
        public long OrderId { get; set; }
        public int ShowId { get; set; }
        public int ScheduleId { get; set; }
        public System.DateTime? CreatedAt { get; set; }
        public System.DateTime? FinishedAt { get; set; }
        public string OrderCode { get; set; }
        public string TransactionCode { get; set; }
        public string PartnerCode { get; set; }
        public string PartnerName { get; set; }
        public string ShowName { get; set; }
        public string ScheduleText { get; set; }
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }
        public string CustomerPhone { get; set; }
        public string? AffiliateCode { get; set; }
        public int SeatCount { get; set; }
        public decimal SubtotalAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal OrderAmount { get; set; }
        public decimal PaymentFee { get; set; }
        public decimal FinalAmount { get; set; }
        public string PaymentMethod { get; set; }
        public string Description { get; set; }
        public string Reason { get; set; }
        public string OrderStatus { get; set; }
        public string TransactionStatus { get; set; }
    }

    public class TicketSeatHistoryModel
    {
        public string QRCodeHash { get; set; } = string.Empty;
        public string TicketStatus { get; set; } = string.Empty;
        public bool CanRevoke { get; set; }
        public int Stt { get; set; }
        public long TicketId { get; set; }
        public string TicketCode { get; set; }
        public string SeatType { get; set; }
        public string SeatPosition { get; set; }
        public decimal Amount { get; set; }
        public int CheckInStatus { get; set; }
        public string CheckInStatusText { get; set; }
        public System.DateTime? CheckInTime { get; set; }
        public string CheckInStaff { get; set; }
        public string LastAction { get; set; }
        public System.DateTime? LastActionAt { get; set; }
        public string LastActionBy { get; set; }
    }

    public class TicketShowDropdown_ResponseData
    {
        public List<TicketShowDropdownItemModel> Shows { get; set; } = new List<TicketShowDropdownItemModel>();
    }

    public class TicketScheduleDropdown_ResponseData
    {
        public List<TicketScheduleDropdownItemModel> Schedules { get; set; } = new List<TicketScheduleDropdownItemModel>();
    }

    public class TicketStatusOptions_ResponseData
    {
        public List<TicketStatusOptionModel> OrderStatuses { get; set; } = new List<TicketStatusOptionModel>();
        public List<TicketStatusOptionModel> TransactionStatuses { get; set; } = new List<TicketStatusOptionModel>();
    }

    public class TicketGetList_ResponseData
    {
        public int TotalRecords { get; set; }
        public List<TicketListItemModel> Tickets { get; set; } = new List<TicketListItemModel>();
    }

    public class TicketGetDetail_ResponseData
    {
        public TicketDetailModel TicketInfo { get; set; }
        public List<TicketSeatHistoryModel> SeatHistories { get; set; } = new List<TicketSeatHistoryModel>();
    }

    public class TicketCancel_ResponseData
    {
        public string RefundState { get; set; } = string.Empty;
        public int? GatewayResponseCode { get; set; }
        public string GatewayResponseMessage { get; set; } = string.Empty;
        public string OrderStatus { get; set; } = string.Empty;
        public string TransactionStatus { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string EmailState { get; set; } = string.Empty;
        public string EmailMessage { get; set; } = string.Empty;
    }

    public class TicketRefundFailed_ResponseData
    {
        public int? GatewayResponseCode { get; set; }
        public string GatewayResponseMessage { get; set; }
        public string RefundState { get; set; }
        public string OrderStatus { get; set; }
        public string TransactionStatus { get; set; }
        public string Reason { get; set; }
        public string EmailState { get; set; } = string.Empty;
        public string EmailMessage { get; set; } = string.Empty;
    }
}
