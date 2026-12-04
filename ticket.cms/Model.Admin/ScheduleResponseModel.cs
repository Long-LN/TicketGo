using DataAccess.Ticket.DTO;
using System;
using System.Collections.Generic;
using System.Text;

namespace Model.Admin
{
    public class ScheduleGetList_ResponseData
    {
        public int TotalRecords { get; set; }
        public ScheduleSalesSummaryDto SalesSummary { get; set; } = new();
        public List<ScheduleDto> Schedules { get; set; } = new List<ScheduleDto>();
    }

    public class ScheduleGetById_ResponseData
    {
        public ScheduleDto ScheduleInfo { get; set; }
        public List<SeatPriceDto> SeatPrices { get; set; } = new List<SeatPriceDto>();
        public List<DynamicRuleDto> DynamicRules { get; set; } = new List<DynamicRuleDto>();
        public List<ActionLogDto> ActionLogs { get; set; } = new List<ActionLogDto>();
        public List<ScheduleLockedSeatDto> LockedSeats { get; set; } = new List<ScheduleLockedSeatDto>();
    }

    public class ScheduleGetCalendar_ResponseData
    {
        public List<ScheduleCalendarDailyDto> DailySummary { get; set; } = new List<ScheduleCalendarDailyDto>();
        public List<ScheduleCalendarFlatDto> FlatList { get; set; } = new List<ScheduleCalendarFlatDto>();
    }

    public class ScheduleGetPriceHistory_ResponseData
    {
        public List<PriceHistoryDto> Histories { get; set; } = new List<PriceHistoryDto>();
    }

    public class ScheduleInsert_ResponseData
    {
        public int NewScheduleId { get; set; }
    }

    public class ScheduleGetSeatMapJson_ResponseData
    {
        public string? BackgroundImageUrl { get; set; }
        public List<SeatMapDto> Seats { get; set; } = new List<SeatMapDto>();
    }

    public class ScheduleGetItemsForSale_ResponseData
    {
        public List<ItemForSaleDto> Items { get; set; } = new List<ItemForSaleDto>();
    }
}
