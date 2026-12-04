using System;
using System.Collections.Generic;

namespace APIClient.Ticket.Admin.Models.ResponseData
{
    public partial class ClientResponse
    {
        public partial class TicketAPIsAdmin
        {
            public class DashboardKpiMetric
            {
                public decimal Value { get; set; }
                public decimal PreviousValue { get; set; }
                public decimal ChangePercent { get; set; }
                public bool IsIncrease { get; set; }
                public bool IsPositiveTrend { get; set; }
                public string ValueType { get; set; } = string.Empty;
                public int DecimalPlaces { get; set; }
            }

            public class DashboardRevenueChart
            {
                public string CurrentPeriodLabel { get; set; } = string.Empty;
                public string PreviousPeriodLabel { get; set; } = string.Empty;
                public List<string> Labels { get; set; } = new List<string>();
                public List<decimal> CurrentPeriodRevenue { get; set; } = new List<decimal>();
                public List<decimal> PreviousPeriodRevenue { get; set; } = new List<decimal>();
            }

            public class DashboardChannelSlice
            {
                public string ChannelType { get; set; } = string.Empty;
                public int OrderCount { get; set; }
                public int TicketCount { get; set; }
                public decimal Revenue { get; set; }
                public decimal RatioPercent { get; set; }
            }

            public class DashboardUpcomingSchedule
            {
                public int ScheduleId { get; set; }
                public string ShowName { get; set; } = string.Empty;
                public DateTime? StartTime { get; set; }
                public string Status { get; set; } = string.Empty;
                public string HallName { get; set; } = string.Empty;
                public int TotalSeats { get; set; }
                public int OccupiedSeats { get; set; }
                public decimal FillRate { get; set; }
            }

            public class DashboardTopShow
            {
                public int ShowId { get; set; }
                public string ShowName { get; set; } = string.Empty;
                public string PosterUrl { get; set; } = string.Empty;
                public int OrderCount { get; set; }
                public int TicketsSold { get; set; }
                public decimal Revenue { get; set; }
            }

            public class DashboardSalesVelocityItem
            {
                public DateTime? SaleDate { get; set; }
                public int OrderCount { get; set; }
                public int TicketsSold { get; set; }
                public decimal DailyRevenue { get; set; }
            }

            public class DashboardOccupancyHeatmapItem
            {
                public string ShowName { get; set; } = string.Empty;
                public DateTime? StartTime { get; set; }
                public int ScheduleId { get; set; }
                public int SoldSeats { get; set; }
                public int CheckedInSeats { get; set; }
                public int TotalCapacity { get; set; }
                public decimal OccupancyRate { get; set; }
            }

            public class DashboardFinanceReconSummary
            {
                public decimal TotalRevenue { get; set; }
                public decimal TotalDiscount { get; set; }
                public decimal TotalRefunds { get; set; }
            }

            public class DashboardFinanceReconDetail
            {
                public DateTime? ReportDate { get; set; }
                public int OrderCount { get; set; }
                public decimal DayRevenue { get; set; }
                public decimal DayDiscount { get; set; }
                public decimal DayRefunds { get; set; }
            }

            public class DashboardOverview
            {
                public int Year { get; set; }
                public int Month { get; set; }
                public DateTime PeriodStart { get; set; }
                public DateTime PeriodEnd { get; set; }
                public DashboardKpiMetric Revenue { get; set; } = new DashboardKpiMetric();
                public DashboardKpiMetric TicketsSold { get; set; } = new DashboardKpiMetric();
                public DashboardKpiMetric OccupancyRate { get; set; } = new DashboardKpiMetric();
                public DashboardKpiMetric CancellationRate { get; set; } = new DashboardKpiMetric();
                public DashboardRevenueChart RevenueChart { get; set; } = new DashboardRevenueChart();
                public List<DashboardChannelSlice> Channels { get; set; } = new List<DashboardChannelSlice>();
                public List<DashboardUpcomingSchedule> UpcomingSchedules { get; set; } = new List<DashboardUpcomingSchedule>();
                public List<DashboardTopShow> TopShows { get; set; } = new List<DashboardTopShow>();
            }

            public class DashboardSalesVelocity
            {
                public List<DashboardSalesVelocityItem> Items { get; set; } = new List<DashboardSalesVelocityItem>();
            }

            public class DashboardOccupancyHeatmap
            {
                public List<DashboardOccupancyHeatmapItem> Items { get; set; } = new List<DashboardOccupancyHeatmapItem>();
            }

            public class DashboardChannelDemographics
            {
                public List<DashboardChannelSlice> Channels { get; set; } = new List<DashboardChannelSlice>();
            }

            public class DashboardFinanceRecon
            {
                public DashboardFinanceReconSummary Summary { get; set; } = new DashboardFinanceReconSummary();
                public List<DashboardFinanceReconDetail> Items { get; set; } = new List<DashboardFinanceReconDetail>();
            }
        }
    }
}
