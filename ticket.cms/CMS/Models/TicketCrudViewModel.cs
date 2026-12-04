using System;
using System.Collections.Generic;

namespace CMS.Models
{
    public class TicketFilterOptionViewModel
    {
        public string Value { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public int? ShowId { get; set; }
    }

    public class TicketManagerViewModel
    {
        public string Keyword { get; set; } = string.Empty;
        public string FromDate { get; set; } = string.Empty;
        public string ToDate { get; set; } = string.Empty;
        public int? ShowId { get; set; }
        public int? ScheduleId { get; set; }
        public string CustomerType { get; set; } = string.Empty;
        public string OrderStatus { get; set; } = string.Empty;
        public string TransactionStatus { get; set; } = string.Empty;
        public List<TicketFilterOptionViewModel> ScheduleOptions { get; set; } = new List<TicketFilterOptionViewModel>();
        public List<TicketFilterOptionViewModel> OrderStatusOptions { get; set; } = new List<TicketFilterOptionViewModel>();
        public List<TicketFilterOptionViewModel> TransactionStatusOptions { get; set; } = new List<TicketFilterOptionViewModel>();
        public List<TicketFilterOptionViewModel> ShowOptions { get; set; } = new List<TicketFilterOptionViewModel>();
    }

    public class TicketListViewModel
    {
        public string Keyword { get; set; } = string.Empty;
        public string FromDate { get; set; } = string.Empty;
        public string ToDate { get; set; } = string.Empty;
        public int? ShowId { get; set; }
        public int? ScheduleId { get; set; }
        public string CustomerType { get; set; } = string.Empty;
        public string OrderStatus { get; set; } = string.Empty;
        public string TransactionStatus { get; set; } = string.Empty;
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalRecords { get; set; }
        public List<TicketListItemViewModel> Tickets { get; set; } = new List<TicketListItemViewModel>();
    }

    public class TicketListItemViewModel
    {
        public long OrderId { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public string OrderCode { get; set; } = string.Empty;
        public string TransactionCode { get; set; } = string.Empty;
        public string PartnerCode { get; set; } = string.Empty;
        public string ShowName { get; set; } = string.Empty;
        public string ScheduleText { get; set; } = string.Empty;
        public string CustomerType { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public string SeatNames { get; set; } = string.Empty;
        public int SeatCount { get; set; }
        public decimal SubtotalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal OrderAmount { get; set; }
        public decimal PaymentFee { get; set; }
        public decimal FinalAmount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string OrderStatus { get; set; } = string.Empty;
        public string TransactionStatus { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public bool CanCancel { get; set; }
        public bool CanRefund { get; set; }
    }

    public class TicketDetailPageViewModel
    {
        public long OrderId { get; set; }
        public TicketDetailViewModel TicketInfo { get; set; } = new TicketDetailViewModel();
        public List<TicketSeatHistoryViewModel> SeatHistories { get; set; } = new List<TicketSeatHistoryViewModel>();
    }

    public class TicketDetailViewModel
    {
        public DateTime? CreatedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public string OrderCode { get; set; } = string.Empty;
        public string TransactionCode { get; set; } = string.Empty;
        public string PartnerCode { get; set; } = string.Empty;
        public string ShowName { get; set; } = string.Empty;
        public string ScheduleText { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public int SeatCount { get; set; }
        public decimal SubtotalAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal OrderAmount { get; set; }
        public decimal PaymentFee { get; set; }
        public decimal FinalAmount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string OrderStatus { get; set; } = string.Empty;
        public string TransactionStatus { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
    }

    public class TicketSeatHistoryViewModel
    {
        public long TicketId { get; set; }
        public string QRCodeHash { get; set; } = string.Empty;
        public string TicketStatus { get; set; } = string.Empty;
        public bool CanRevoke { get; set; }
        public string LastAction { get; set; } = string.Empty;
        public DateTime? LastActionAt { get; set; }
        public string LastActionBy { get; set; } = string.Empty;
        public int Stt { get; set; }
        public string TicketCode { get; set; } = string.Empty;
        public string SeatType { get; set; } = string.Empty;
        public string SeatPosition { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string CheckInStatusText { get; set; } = string.Empty;
        public DateTime? CheckInTime { get; set; }
        public string CheckInStaff { get; set; } = string.Empty;
    }
}
