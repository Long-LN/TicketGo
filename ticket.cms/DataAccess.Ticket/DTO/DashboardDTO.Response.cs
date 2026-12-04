using System;
using System.Collections.Generic;

namespace DataAccess.Ticket.DTO
{
    public class DashboardOverviewMonthSummaryRawItem
    {
        public int StatYear { get; set; }
        public int StatMonth { get; set; }
        public DateTime? PeriodStart { get; set; }
        public DateTime? PeriodEnd { get; set; }
        public object? TotalOrders { get; set; }
        public object? TotalRevenue { get; set; }
        public object? TotalSubRevenue { get; set; }
        public object? TotalDiscount { get; set; }
        public object? TotalTicketsSold { get; set; }
        public object? FnBRevenue { get; set; }
        public object? B2BOrders { get; set; }
        public object? B2COrders { get; set; }
        public object? SchedulesThisMonth { get; set; }
    }

    public class DashboardOverviewPreviousPeriodRawItem
    {
        public object? PrevOrders { get; set; }
        public object? PrevRevenue { get; set; }
        public object? PrevTicketsSold { get; set; }
    }

    public class DashboardOverviewTopShowRawItem
    {
        public int ShowID { get; set; }
        public string? ShowName { get; set; }
        public string? PosterUrl { get; set; }
        public object? OrderCount { get; set; }
        public object? Revenue { get; set; }
        public object? TicketsSold { get; set; }
    }

    public class DashboardOverviewRecentDayRawItem
    {
        public DateTime? OrderDate { get; set; }
        public object? OrderCount { get; set; }
        public object? Revenue { get; set; }
        public object? TicketsSold { get; set; }
    }

    public class DashboardUpcomingScheduleRawItem
    {
        public int ScheduleId { get; set; }
        public string? ShowName { get; set; }
        public DateTime? StartTime { get; set; }
        public string? Status { get; set; }
        public string? HallName { get; set; }
        public object? TotalSeats { get; set; }
        public object? OccupiedSeats { get; set; }
        public object? FillRate { get; set; }
    }

    public class DashboardSalesVelocityRawItem
    {
        public DateTime? SaleDate { get; set; }
        public object? OrderCount { get; set; }
        public object? TicketsSold { get; set; }
        public object? DailyRevenue { get; set; }
    }

    public class DashboardOccupancyHeatmapRawItem
    {
        public string? ShowName { get; set; }
        public DateTime? StartTime { get; set; }
        public int ScheduleId { get; set; }
        public object? SoldSeats { get; set; }
        public object? CheckedInSeats { get; set; }
        public object? TotalCapacity { get; set; }
        public object? OccupancyRate { get; set; }
    }

    public class DashboardChannelDemographicsRawItem
    {
        public string? ChannelType { get; set; }
        public object? OrderCount { get; set; }
        public object? TicketCount { get; set; }
        public object? Revenue { get; set; }
    }

    public class DashboardFinanceReconSummaryRawItem
    {
        public object? TotalRevenue { get; set; }
        public object? TotalDiscount { get; set; }
        public object? TotalRefunds { get; set; }
    }

    public class DashboardFinanceReconDetailRawItem
    {
        public DateTime? ReportDate { get; set; }
        public object? OrderCount { get; set; }
        public object? DayRevenue { get; set; }
        public object? DayDiscount { get; set; }
        public object? DayRefunds { get; set; }
    }

    public class DashboardAdminOverviewSummaryRawItem
    {
        public DateTime? PeriodStart { get; set; }
        public DateTime? PeriodEnd { get; set; }
        public object? Revenue { get; set; }
        public object? RevenueGrowth { get; set; }
        public object? PreviousRevenue { get; set; }
        public object? TicketsSold { get; set; }
        public object? TicketsGrowth { get; set; }
        public object? PreviousTicketsSold { get; set; }
        public object? AvgFillRate { get; set; }
        public object? FillRateGrowth { get; set; }
        public object? CancelRate { get; set; }
        public object? CancelRateGrowth { get; set; }
        public object? FilterMonth { get; set; }
        public object? FilterYear { get; set; }
        public object? OccupancyRate { get; set; }
        public object? PreviousOccupancyRate { get; set; }
        public object? CancellationRate { get; set; }
        public object? PreviousCancellationRate { get; set; }
    }

    public class DashboardAdminRevenueByDayRawItem
    {
        public int DayOfMonth { get; set; }
        public object? CurrentRevenue { get; set; }
        public object? PreviousRevenue { get; set; }
    }

    public class DashboardAdminChannelShareRawItem
    {
        public string? CustomerType { get; set; }
        public object? RevenueShare { get; set; }
        public object? TicketShare { get; set; }
    }

    public class GetDashboardOverviewRawResponse : BaseActionResponse
    {
        public List<DashboardOverviewMonthSummaryRawItem> MonthSummary { get; set; } = new List<DashboardOverviewMonthSummaryRawItem>();
        public List<DashboardOverviewPreviousPeriodRawItem> PreviousPeriodSummary { get; set; } = new List<DashboardOverviewPreviousPeriodRawItem>();
        public List<DashboardOverviewTopShowRawItem> TopShows { get; set; } = new List<DashboardOverviewTopShowRawItem>();
        public List<DashboardOverviewRecentDayRawItem> RecentDays { get; set; } = new List<DashboardOverviewRecentDayRawItem>();
        public List<DashboardUpcomingScheduleRawItem> UpcomingSchedules { get; set; } = new List<DashboardUpcomingScheduleRawItem>();
    }

    public class GetDashboardSalesVelocityRawResponse : BaseActionResponse
    {
        public List<DashboardSalesVelocityRawItem> Items { get; set; } = new List<DashboardSalesVelocityRawItem>();
    }

    public class GetDashboardOccupancyHeatmapRawResponse : BaseActionResponse
    {
        public List<DashboardOccupancyHeatmapRawItem> Items { get; set; } = new List<DashboardOccupancyHeatmapRawItem>();
    }

    public class GetDashboardChannelDemographicsRawResponse : BaseActionResponse
    {
        public List<DashboardChannelDemographicsRawItem> Items { get; set; } = new List<DashboardChannelDemographicsRawItem>();
    }

    public class GetDashboardFinanceReconRawResponse : BaseActionResponse
    {
        public DashboardFinanceReconSummaryRawItem? Summary { get; set; }
        public List<DashboardFinanceReconDetailRawItem> Items { get; set; } = new List<DashboardFinanceReconDetailRawItem>();
    }

    public class GetDashboardAdminRawResponse : BaseActionResponse
    {
        public List<DashboardAdminOverviewSummaryRawItem> Summary { get; set; } = new List<DashboardAdminOverviewSummaryRawItem>();
        public List<DashboardUpcomingScheduleRawItem> UpcomingSchedules { get; set; } = new List<DashboardUpcomingScheduleRawItem>();
        public List<DashboardAdminRevenueByDayRawItem> RevenueByDay { get; set; } = new List<DashboardAdminRevenueByDayRawItem>();
        public List<DashboardAdminChannelShareRawItem> ChannelShares { get; set; } = new List<DashboardAdminChannelShareRawItem>();
        public List<DashboardOverviewTopShowRawItem> TopShows { get; set; } = new List<DashboardOverviewTopShowRawItem>();
    }
}
