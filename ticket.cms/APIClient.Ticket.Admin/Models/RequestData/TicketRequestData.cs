using System;

namespace APIClient.Ticket.Admin.Models.RequestData
{
    public partial class ClientRequest
    {
        public partial class TicketAPIsAdmin
        {
            public class TicketRevokeLocal
            {
                public long TicketId { get; set; }
                public string Reason { get; set; } = string.Empty;
                public string ActionBy { get; set; } = string.Empty;
            }
            public class TicketShowDropdown
            {
                public string Keyword { get; set; }
            }

            public class TicketScheduleDropdown
            {
                public int? ShowId { get; set; }
                public DateTime? FromDate { get; set; }
                public DateTime? ToDate { get; set; }
            }

            public class TicketStatusOptions
            {
            }

            public class TicketGetList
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

            public class TicketGetDetail
            {
                public long OrderId { get; set; }
            }

            public class TicketCancel
            {
                public long OrderId { get; set; }
                public string Reason { get; set; }
                public string ActionBy { get; set; }
            }

            public class TicketRefundFailed
            {
                public long OrderId { get; set; }
                public string Reason { get; set; }
                public string ActionBy { get; set; }
            }
        }
    }
}
