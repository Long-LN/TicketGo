using System;
using System.Collections.Generic;
using System.Text;

namespace APIClient.Ticket.Admin.Models
{
    public partial class ClientResponse
    {
        public partial class TicketAPIsAdmin
        {
            public class ScheduleGetList
            {
                public int TotalRecords { get; set; }
                public ScheduleSalesSummary SalesSummary { get; set; } = new();
                public List<ScheduleDto> Schedules { get; set; } = new List<ScheduleDto>();
            }

            public class ScheduleSalesSummary
            {
                public long TotalSoldSeats { get; set; }
                public long TotalSaleableSeats { get; set; }
                public decimal FillRate { get; set; }
            }

            public class ScheduleGetById
            {
                public ScheduleDto ScheduleInfo { get; set; }
                public List<SeatPriceDto> SeatPrices { get; set; } = new List<SeatPriceDto>();
                public List<DynamicRuleDto> DynamicRules { get; set; } = new List<DynamicRuleDto>();
                public List<ActionLogDto> ActionLogs { get; set; } = new List<ActionLogDto>();
                public List<ScheduleLockedSeatDto> LockedSeats { get; set; } = new List<ScheduleLockedSeatDto>();
            }

            public class ScheduleGetCalendar
            {
                public List<ScheduleCalendarDailyDto> DailySummary { get; set; } = new List<ScheduleCalendarDailyDto>();
                public List<ScheduleCalendarFlatDto> FlatList { get; set; } = new List<ScheduleCalendarFlatDto>();
            }

            public class ScheduleGetPriceHistory
            {
                public List<PriceHistoryDto> Histories { get; set; } = new List<PriceHistoryDto>();
            }

            public class ScheduleInsert { public int NewScheduleId { get; set; } }

            // Các Models nội bộ dùng chung cho Schedule
            public class ScheduleDto
            {
                public int ScheduleId { get; set; }
                public int ShowID { get; set; }
                public string ShowCode { get; set; }
                public string ShowName { get; set; }
                public string ShowType { get; set; }
                public string AvatarUrl { get; set; }
                public string PosterUrl { get; set; }
                public int HallId { get; set; }
                public string HallName { get; set; }
                public string VenueName { get; set; }
                public DateTime StartTime { get; set; }
                public DateTime StartDate { get; set; }
                public DateTime? EndTime { get; set; }
                public int? Duration { get; set; }
                public string Status { get; set; }
                public bool? CanConfigure { get; set; }
                public bool? CanEditMetadata { get; set; }
                public bool? CanManageSeats { get; set; }
                public bool? CanDelete { get; set; }
                public bool? CanCancel { get; set; }
                public DateTime? OpenSaleTime { get; set; }
                public DateTime? CloseSaleTime { get; set; }
                public DateTime? CheckInTime { get; set; }
                public DateTime? CheckInEndTime { get; set; }
                public string ResponsibleStaff { get; set; }
                public string Notes { get; set; }
                public DateTime? CreatedAt { get; set; }
                public string CreatedBy { get; set; }
                public DateTime? LastModify { get; set; }
                public string ModifiedBy { get; set; }
                public int TotalSeats { get; set; }
                public int AvailableSeats { get; set; }
                public int PayingSeats { get; set; }
                public int SoldSeats { get; set; }
                public int SoldCount { get; set; }
                public int BlockedSeats { get; set; }
                public decimal FillRate { get; set; }
                public string BlockedSeatNames_String { get; set; }
                public string ReasonBlockSeats { get; set; }
            }

            public class ScheduleCalendarDailyDto
            {
                public DateTime PerformDate { get; set; }
                public int ScheduleCount { get; set; }
                public string SchedulesJson { get; set; }
            }

            public class ScheduleCalendarFlatDto
            {
                public int ScheduleId { get; set; }
                public int ShowID { get; set; }
                public string ShowCode { get; set; }
                public string ShowName { get; set; }
                public string PosterUrl { get; set; }
                public string AvatarUrl { get; set; }
                public int HallId { get; set; }
                public string HallName { get; set; }
                public string VenueName { get; set; }
                public DateTime StartTime { get; set; }
                public DateTime? EndTime { get; set; }
                public int? Duration { get; set; }
                public string Status { get; set; }
                public DateTime PerformDate { get; set; }
            }

            public class SeatPriceDto
            {
                public int HallSeatTypeId { get; set; }
                public string Color { get; set; }
                public long DefaultPrice { get; set; }
                public bool IsOverridePrice { get; set; }
                public int ItemPriceID { get; set; }
                public int ItemID { get; set; }
                public string ItemCode { get; set; }
                public string SeatTypeName { get; set; }
                public long Price { get; set; }
                public DateTime? ValidFrom { get; set; }
            }

            public class DynamicRuleDto
            {
                public int RuleId { get; set; }
                public string RuleName { get; set; }
                public int RuleType { get; set; }
                public string ConditionOperator { get; set; }
                public decimal ConditionValue { get; set; }
                public decimal AdjustmentPercent { get; set; }
                public decimal AdjustmentValue { get; set; }
                public int AdjustmentType { get; set; }
                public DateTime? ValidFrom { get; set; }
                public DateTime? ValidTo { get; set; }
                public bool IsEnabledForSchedule { get; set; }
            }

            public class ActionLogDto
            {
                public long LogID { get; set; }
                public int ScheduleId { get; set; }
                public string Action { get; set; }
                public string Reason { get; set; }
                public string ActionBy { get; set; }
                public DateTime ActionAt { get; set; }
            }

            public class ScheduleLockedSeatDto
            {
                public long ShowSeatID { get; set; }
                public string SeatName { get; set; }
                public string SeatTypeName { get; set; }
                public string Status { get; set; }
                public string ReasonBlockSeats { get; set; }
            }

            public class PriceHistoryDto
            {
                public long HistoryID { get; set; }
                public int ScheduleId { get; set; }
                public int ItemID { get; set; }
                public string ItemName { get; set; }
                public long? OldPrice { get; set; }
                public long? NewPrice { get; set; }
                public long? PriceDelta { get; set; }
                public string Reason { get; set; }
                public string CreatedBy { get; set; }
                public DateTime CreatedAt { get; set; }
                public string LogType { get; set; }
                public string LogTypeName { get; set; }
                public int? RuleId { get; set; }
                public string RuleName { get; set; }
                public string RuleTypeName { get; set; }
                public string AdjustmentDesc { get; set; }
            }

            public class SeatMapDto
            {
                public int SeatID { get; set; }
                public long ShowSeatID { get; set; }
                public string SeatName { get; set; }
                public string RowName { get; set; }
                public int SeatNumber { get; set; }
                public string SeatType { get; set; }
                public string Color { get; set; }
                public long? CurrentPrice { get; set; }
                public string SeatStatus { get; set; }
                public string HtmlCssClass { get; set; }
                public int? GridRow { get; set; }
                public int? GridColumn { get; set; }
                public decimal Pos_X { get; set; }
                public decimal Pos_Y { get; set; }
                public decimal Width { get; set; }
                public decimal Height { get; set; }
            }

            public class ScheduleGetSeatMapJson
            {
                public string? BackgroundImageUrl { get; set; }
                public List<SeatMapDto> Seats { get; set; } = new List<SeatMapDto>();
            }

            public class ItemForSaleDto
            {
                public int? ItemID { get; set; }
                public string SeatType { get; set; }
                public long OriginalPrice { get; set; }
                public string Color { get; set; }
                public long BasePrice { get; set; }
                public decimal? DynamicPrice { get; set; }
                public int? AppliedRuleId { get; set; }
            }

            public class ScheduleGetItemsForSale
            {
                public List<ItemForSaleDto> Items { get; set; } = new List<ItemForSaleDto>();
            }
        }
    }
}
