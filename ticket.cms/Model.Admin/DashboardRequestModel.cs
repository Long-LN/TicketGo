using System;
using System.ComponentModel.DataAnnotations;
using Lib.Utils.Models;

namespace Model.Admin
{
    public class DashboardOverview_RequestData : RequestData
    {
        [Range(2000, 3000)]
        public int Year { get; set; }

        [Range(1, 12)]
        public int Month { get; set; }
    }

    public class DashboardSalesVelocity_RequestData : RequestData
    {
        public int? ShowId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class DashboardOccupancyHeatmap_RequestData : RequestData
    {
        public int? ShowId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class DashboardChannelDemographics_RequestData : RequestData
    {
        public int? ShowId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class DashboardFinanceRecon_RequestData : RequestData
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }
}
