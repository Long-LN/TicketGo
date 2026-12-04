using System;

namespace APIClient.Ticket.Admin.Models
{
    public partial class ClientRequest
    {
        public partial class TicketAPIsAdmin
        {
            public class ReportSalesSummary
            {
                public DateTime FromDate { get; set; }
                public DateTime ToDate { get; set; }
                public int? ShowID { get; set; }
                public int? ScheduleID { get; set; }
                public string? KeyWord { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 20;
            }

            public class ReportSalesDetail
            {
                public DateTime FromDate { get; set; }
                public DateTime ToDate { get; set; }
                public int? ShowID { get; set; }
                public int? ScheduleID { get; set; }
                public string? KeyWord { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 20;
            }

            public class ReportCancelDetail
            {
                public DateTime FromDate { get; set; }
                public DateTime ToDate { get; set; }
                public int? ShowID { get; set; }
                public int? ScheduleID { get; set; }
                public string? CancelType { get; set; }
                public string? KeyWord { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 20;
            }
        }
    }
}
