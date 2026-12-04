using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DTO
{
    public class CancelScheduleRequest
    {
        public int ScheduleId { get; set; }
        public string CancelReason { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class ChangeScheduleStatusRequest
    {
        public int ScheduleID { get; set; }
        public string Status { get; set; }
        public string CancelReason { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class DeleteScheduleRequest
    {
        public int ScheduleId { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class GetScheduleByIdRequest
    {
        public int ScheduleId { get; set; }
    }

    public class GetScheduleCalendarRequest
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int? ShowID { get; set; }
        public int? HallId { get; set; }
        public string Status { get; set; }
    }

    public class GetScheduleListRequest
    {
        public int? ShowID { get; set; }
        public int? HallId { get; set; }
        public string Keyword { get; set; }
        public string Status { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class GetSchedulePriceHistoryRequest
    {
        public int ScheduleId { get; set; }
        public string LogType { get; set; } = "ALL";
    }

    public class InsertScheduleRequest
    {
        public int ShowID { get; set; }
        public int HallId { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public DateTime? OpenSaleTime { get; set; }
        public DateTime? CloseSaleTime { get; set; }
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckInEndTime { get; set; }
        public int? Duration { get; set; }
        public string ResponsibleStaff { get; set; }
        public string Notes { get; set; }
        public string CreatedBy { get; set; }
    }

    public class LockSeatsRequest
    {
        public int ScheduleId { get; set; }
        public string SeatIdsJson { get; set; }
        public string LockReason { get; set; }
        public string LockedBy { get; set; }
    }

    public class UnlockSeatsRequest
    {
        public int ScheduleId { get; set; }
        public string SeatIdsJson { get; set; }
        public string UnlockedBy { get; set; }
    }

    public class SetSchedulePriceRequest
    {
        public int ScheduleId { get; set; }
        public string PriceJson { get; set; }
        public string DynamicRuleIdsJson { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class UpdateScheduleRequest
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
        public string ResponsibleStaff { get; set; }
        public string Notes { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class UpdateScheduleStatusRequest
    {
        public int ScheduleId { get; set; }
        public string Status { get; set; }
        public string CancelReason { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class GetSeatMapJsonRequest
    {
        public int ScheduleId { get; set; }
    }

    public class GetItemsForSaleByScheduleRequest
    {
        public int ScheduleId { get; set; }
    }

    public class AutoRefundByScheduleRequest
    {
        public int ScheduleId { get; set; }
    }

    public class RefundInfo
    {
        public List<OrderRefundModel> ListOrderRefund { get; set; }
        public int WebsiteID { get; set; }
        public string AccountNameReceiver { get; set; }
    }
}
