using System;

namespace APIClient.Ticket.Admin.Models.RequestData
{
    public partial class ClientRequest
    {
        public partial class TicketAPIsAdmin
        {
            public class DashboardOverview
            {
                public int Year { get; set; }
                public int Month { get; set; }
            }

            public class DashboardSalesVelocity
            {
                public int? ShowId { get; set; }
                public DateTime? FromDate { get; set; }
                public DateTime? ToDate { get; set; }
            }

            public class DashboardOccupancyHeatmap
            {
                public int? ShowId { get; set; }
                public DateTime? FromDate { get; set; }
                public DateTime? ToDate { get; set; }
            }

            public class DashboardChannelDemographics
            {
                public int? ShowId { get; set; }
                public DateTime? FromDate { get; set; }
                public DateTime? ToDate { get; set; }
            }

            public class DashboardFinanceRecon
            {
                public DateTime? FromDate { get; set; }
                public DateTime? ToDate { get; set; }
            }
        }
    }
}
