using System;

namespace DataAccess.Ticket.DTO
{
    public class GetDashboardOverviewRequest
    {
        public DateTime? AsOfDate { get; set; }
    }

    public class GetDashboardAdminRequest
    {
        public int? Year { get; set; }
        public int? Month { get; set; }
    }

    public class GetDashboardSalesVelocityRequest
    {
        public int? ShowId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class GetDashboardOccupancyHeatmapRequest
    {
        public int? ShowId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class GetDashboardChannelDemographicsRequest
    {
        public int? ShowId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class GetDashboardFinanceReconRequest
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }
}
