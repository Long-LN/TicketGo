using System;
using System.Collections.Generic;

namespace APIClient.Ticket.Admin.Models.ResponseData
{
    public partial class ClientResponse
    {
        public partial class TicketAPIsAdmin
        {
            public class TicketShowDropdown
            {
                public List<TicketShowDropdownItemDto> Shows { get; set; } = new List<TicketShowDropdownItemDto>();
            }

            public class TicketScheduleDropdown
            {
                public List<TicketScheduleDropdownItemDto> Schedules { get; set; } = new List<TicketScheduleDropdownItemDto>();
            }

            public class TicketStatusOptions
            {
                public List<TicketStatusOptionDto> OrderStatuses { get; set; } = new List<TicketStatusOptionDto>();
                public List<TicketStatusOptionDto> TransactionStatuses { get; set; } = new List<TicketStatusOptionDto>();
            }

            public class TicketGetList
            {
                public int TotalRecords { get; set; }
                public List<TicketListItemDto> Tickets { get; set; } = new List<TicketListItemDto>();
            }

            public class TicketGetDetail
            {
                public TicketDetailDto TicketInfo { get; set; }
                public List<TicketSeatHistoryDto> SeatHistories { get; set; } = new List<TicketSeatHistoryDto>();
            }

            public class TicketCancel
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

            public class TicketRefundFailed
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

            public class TicketShowDropdownItemDto
            {
                public int ShowId { get; set; }
                public string ShowCode { get; set; }
                public string ShowName { get; set; }
                public string Status { get; set; }
            }

            public class TicketScheduleDropdownItemDto
            {
                public int ScheduleId { get; set; }
                public int ShowId { get; set; }
                public string ShowName { get; set; }
                public DateTime? StartTime { get; set; }
                public DateTime? EndTime { get; set; }
                public string Status { get; set; }
            }

            public class TicketStatusOptionDto
            {
                public string Value { get; set; }
                public string Text { get; set; }
            }

            public class TicketListItemDto
            {
                public long OrderId { get; set; }
                public int ShowId { get; set; }
                public int ScheduleId { get; set; }
                public DateTime? CreatedAt { get; set; }
                public DateTime? FinishedAt { get; set; }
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

            public class TicketDetailDto
            {
                public long OrderId { get; set; }
                public int ShowId { get; set; }
                public int ScheduleId { get; set; }
                public DateTime? CreatedAt { get; set; }
                public DateTime? FinishedAt { get; set; }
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

            public class TicketSeatHistoryDto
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
                public DateTime? CheckInTime { get; set; }
                public string CheckInStaff { get; set; }
                public string LastAction { get; set; }
                public DateTime? LastActionAt { get; set; }
                public string LastActionBy { get; set; }
            }

        }
    }
}
