using System;
using System.Collections.Generic;

namespace Model.Admin
{
    public class DashboardKpiMetricModel
    {
        public decimal Value { get; set; }
        public decimal PreviousValue { get; set; }
        public decimal ChangePercent { get; set; }
        public bool IsIncrease { get; set; }
        public bool IsPositiveTrend { get; set; }
        public string ValueType { get; set; } = string.Empty;
        public int DecimalPlaces { get; set; }
    }

    public class DashboardRevenueChartModel
    {
        public string CurrentPeriodLabel { get; set; } = string.Empty;
        public string PreviousPeriodLabel { get; set; } = string.Empty;
        public List<string> Labels { get; set; } = new List<string>();
        public List<decimal> CurrentPeriodRevenue { get; set; } = new List<decimal>();
        public List<decimal> PreviousPeriodRevenue { get; set; } = new List<decimal>();
    }

    public class DashboardChannelSliceModel
    {
        public string ChannelType { get; set; } = string.Empty;
        public int OrderCount { get; set; }
        public int TicketCount { get; set; }
        public decimal Revenue { get; set; }
        public decimal RatioPercent { get; set; }
    }

    public class DashboardUpcomingScheduleModel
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

    public class DashboardTopShowModel
    {
        public int ShowId { get; set; }
        public string ShowName { get; set; } = string.Empty;
        public string PosterUrl { get; set; } = string.Empty;
        public int OrderCount { get; set; }
        public int TicketsSold { get; set; }
        public decimal Revenue { get; set; }
    }

    public class DashboardSalesVelocityItemModel
    {
        public DateTime? SaleDate { get; set; }
        public int OrderCount { get; set; }
        public int TicketsSold { get; set; }
        public decimal DailyRevenue { get; set; }
    }

    public class DashboardOccupancyHeatmapItemModel
    {
        public string ShowName { get; set; } = string.Empty;
        public DateTime? StartTime { get; set; }
        public int ScheduleId { get; set; }
        public int SoldSeats { get; set; }
        public int CheckedInSeats { get; set; }
        public int TotalCapacity { get; set; }
        public decimal OccupancyRate { get; set; }
    }

    public class DashboardFinanceReconSummaryModel
    {
        public decimal TotalRevenue { get; set; }
        public decimal TotalDiscount { get; set; }
        public decimal TotalRefunds { get; set; }
    }

    public class DashboardFinanceReconDetailModel
    {
        public DateTime? ReportDate { get; set; }
        public int OrderCount { get; set; }
        public decimal DayRevenue { get; set; }
        public decimal DayDiscount { get; set; }
        public decimal DayRefunds { get; set; }
    }

    public class DashboardOverview_ResponseData
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
        public DashboardKpiMetricModel Revenue { get; set; } = new DashboardKpiMetricModel();
        public DashboardKpiMetricModel TicketsSold { get; set; } = new DashboardKpiMetricModel();
        public DashboardKpiMetricModel OccupancyRate { get; set; } = new DashboardKpiMetricModel();
        public DashboardKpiMetricModel CancellationRate { get; set; } = new DashboardKpiMetricModel();
        public DashboardRevenueChartModel RevenueChart { get; set; } = new DashboardRevenueChartModel();
        public List<DashboardChannelSliceModel> Channels { get; set; } = new List<DashboardChannelSliceModel>();
        public List<DashboardUpcomingScheduleModel> UpcomingSchedules { get; set; } = new List<DashboardUpcomingScheduleModel>();
        public List<DashboardTopShowModel> TopShows { get; set; } = new List<DashboardTopShowModel>();
    }

    public class DashboardSalesVelocity_ResponseData
    {
        public List<DashboardSalesVelocityItemModel> Items { get; set; } = new List<DashboardSalesVelocityItemModel>();
    }

    public class DashboardOccupancyHeatmap_ResponseData
    {
        public List<DashboardOccupancyHeatmapItemModel> Items { get; set; } = new List<DashboardOccupancyHeatmapItemModel>();
    }

    public class DashboardChannelDemographics_ResponseData
    {
        public List<DashboardChannelSliceModel> Channels { get; set; } = new List<DashboardChannelSliceModel>();
    }

    public class DashboardFinanceRecon_ResponseData
    {
        public DashboardFinanceReconSummaryModel Summary { get; set; } = new DashboardFinanceReconSummaryModel();
        public List<DashboardFinanceReconDetailModel> Items { get; set; } = new List<DashboardFinanceReconDetailModel>();
    }
}
