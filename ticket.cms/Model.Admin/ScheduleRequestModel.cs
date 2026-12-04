using System;
using System.Collections.Generic;
using System.Text;

namespace Model.Admin
{
    public class ScheduleCancel_RequestData
    {
        public int ScheduleId { get; set; }
        public string CancelReason { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class ScheduleChangeStatus_RequestData
    {
        public int ScheduleID { get; set; }
        public string Status { get; set; }
        public string? CancelReason { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class ScheduleDelete_RequestData
    {
        public int ScheduleId { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class ScheduleGetById_RequestData
    {
        public int ScheduleId { get; set; }
    }

    public class ScheduleGetCalendar_RequestData
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int? ShowID { get; set; }
        public int? HallId { get; set; }
        public string? Status { get; set; }
    }

    public class ScheduleGetList_RequestData
    {
        public int? ShowID { get; set; }
        public int? HallId { get; set; }
        public string? Keyword { get; set; }
        public string? Status { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class ScheduleGetPriceHistory_RequestData
    {
        public int ScheduleId { get; set; }
        public string LogType { get; set; } = "ALL";
    }

    public class ScheduleInsert_RequestData
    {
        public int ShowID { get; set; }
        public int HallId { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public DateTime OpenSaleTime { get; set; }
        public DateTime CloseSaleTime { get; set; }
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckInEndTime { get; set; }
        public int Duration { get; set; }
        public string? ResponsibleStaff { get; set; }
        public string? Notes { get; set; }
        public string CreatedBy { get; set; }
    }

    public class ScheduleLockSeats_RequestData
    {
        public int ScheduleId { get; set; }
        public string? SeatIdsJson { get; set; }
        public string? LockReason { get; set; }
        public string? LockedBy { get; set; }
    }

    public class ScheduleUnlockSeats_RequestData
    {
        public int ScheduleId { get; set; }
        public string SeatIdsJson { get; set; }
        public string UnlockedBy { get; set; }
    }

    public class ScheduleSetPrice_RequestData
    {
        public int ScheduleId { get; set; }
        public string PriceJson { get; set; }
        public string DynamicRuleIdsJson { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class ScheduleUpdate_RequestData
    {
        public int ScheduleId { get; set; }
        public int HallId { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public DateTime? OpenSaleTime { get; set; }
        public DateTime? CloseSaleTime { get; set; }
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckInEndTime { get; set; }
        public int? Duration { get; set; }
        public string? ResponsibleStaff { get; set; }
        public string? Notes { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class ScheduleUpdateStatus_RequestData
    {
        public int ScheduleId { get; set; }
        public string Status { get; set; }
        public string CancelReason { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class ScheduleGetSeatMapJson_RequestData
    {
        public int ScheduleId { get; set; }
    }

    public class ScheduleGetItemsForSale_RequestData
    {
        public int ScheduleId { get; set; }
    }
}
