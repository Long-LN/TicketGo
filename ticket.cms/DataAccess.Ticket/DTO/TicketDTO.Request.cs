using System;

namespace DataAccess.Ticket.DTO
{
    public class GetTicketShowDropdownRequest
    {
        public string Keyword { get; set; }
    }

    public class GetTicketScheduleDropdownRequest
    {
        public int? ShowId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class GetTicketListRequest
    {
        public string Keyword { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int? ShowId { get; set; }
        public int? ScheduleId { get; set; }
        public string CustomerType { get; set; }
        public string OrderStatus { get; set; }
        public string TransactionStatus { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class GetTicketDetailRequest
    {
        public long OrderId { get; set; }
    }

    public class RevokeTicketRequest
    {
        public long TicketId { get; set; }
        public string Reason { get; set; }
        public string ActionType { get; set; }
        public string CreatedBy { get; set; }
        public string Source { get; set; }
    }

    public class RefundFailedTicketRequest
    {
        public long OrderId { get; set; }
        public string Reason { get; set; }
        public string ActionBy { get; set; }
    }

    public class CancelOrderRequest
    {
        public long OrderId { get; set; }
        public string Reason { get; set; }
        public string CancelledBy { get; set; }
    }
}
