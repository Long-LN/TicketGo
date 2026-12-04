using System;
using System.Collections.Generic;

namespace DataAccess.Ticket.DTO
{
    public class TicketShowDropdownRawItem
    {
        public int ShowID { get; set; }
        public string ShowCode { get; set; }
        public string ShowName { get; set; }
        public string Status { get; set; }
    }

    public class TicketScheduleDropdownRawItem
    {
        public int ScheduleId { get; set; }
        public int ShowID { get; set; }
        public string ShowName { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string Status { get; set; }
    }

    public class TicketListRawItem
    {
        public long OrderID { get; set; }
        public int ShowID { get; set; }
        public int ScheduleId { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string PaymentCode { get; set; }
        public string TransCode_Gateway { get; set; }
        public string PartnerCode { get; set; }
        public string ShowName { get; set; }
        public string CustomerType { get; set; }
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }
        public string CustomerPhone { get; set; }
        public string? AffiliateCode { get; set; }
        public string SeatNames { get; set; } = string.Empty;
        public int SeatCount { get; set; }
        public object SubtotalAmount { get; set; }
        public object DiscountAmount { get; set; }
        public object CommissionAmount { get; set; } = 0m;
        public object TotalAmount { get; set; }
        public object FeeAmount { get; set; }
        public string PaymentMethod { get; set; }
        public DateTime? StartTime { get; set; }
        public string GatewayPaymentMethod { get; set; }
        public string GatewayDescription { get; set; }
        public DateTime? TransactionUpdatedAt { get; set; }
        public string OrderStatus { get; set; }
        public string TransactionStatus { get; set; }
        public string Reason { get; set; }
        public string PartnerName { get; set; }
        public int TotalRecords { get; set; }
    }

    public class TicketDetailRawData
    {
        public long OrderID { get; set; }
        public int ShowID { get; set; }
        public int ScheduleId { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public string PaymentCode { get; set; }
        public string TransCode_Gateway { get; set; }
        public string PartnerCode { get; set; }
        public string PartnerName { get; set; }
        public string ShowName { get; set; }
        public string ShowSchedule { get; set; }
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }
        public string BuyerEmail { get; set; }
        public string BuyerName { get; set; }
        public string CustomerPhone { get; set; }
        public string? AffiliateCode { get; set; }
        public int TotalSeat { get; set; }
        public object GatewayAmount { get; set; }
        public object TotalAmount { get; set; }
        public object SubtotalAmount { get; set; }
        public object DiscountAmount { get; set; }
        public object FeeAmount { get; set; }
        public string PaymentMethod { get; set; }
        public string GatewayPaymentMethod { get; set; }
        public string GatewayDescription { get; set; }
        public string Reason { get; set; }
        public string OrderStatus { get; set; }
        public string TransactionStatus { get; set; }
    }

    public class TicketSeatHistoryRawItem
    {
        public string QRCodeHash { get; set; } = string.Empty;
        public string TicketStatus { get; set; } = string.Empty;
        public bool CanRevoke { get; set; }
        public long STT { get; set; }
        public long TicketID { get; set; }
        public string TicketCode { get; set; }
        public string SeatType { get; set; }
        public string SeatPosition { get; set; }
        public object UnitPrice { get; set; }
        public short CheckInStatus { get; set; }
        public string CheckInStatusLabel { get; set; }
        public DateTime? CheckInTime { get; set; }
        public string CheckInBy { get; set; }
        public string LastAction { get; set; }
        public DateTime? LastActionAt { get; set; }
        public string LastActionBy { get; set; }
    }

    public class GetTicketListRawResponse : BaseActionResponse
    {
        public int TotalRecords { get; set; }
        public List<TicketListRawItem> Tickets { get; set; } = new List<TicketListRawItem>();
    }

    public class GetTicketShowDropdownRawResponse : BaseActionResponse
    {
        public List<TicketShowDropdownRawItem> Shows { get; set; } = new List<TicketShowDropdownRawItem>();
    }

    public class GetTicketScheduleDropdownRawResponse : BaseActionResponse
    {
        public List<TicketScheduleDropdownRawItem> Schedules { get; set; } = new List<TicketScheduleDropdownRawItem>();
    }

    public class GetTicketDetailRawResponse : BaseActionResponse
    {
        public TicketDetailRawData TicketInfo { get; set; }
        public List<TicketSeatHistoryRawItem> SeatHistories { get; set; } = new List<TicketSeatHistoryRawItem>();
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
