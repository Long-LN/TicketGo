using System;
using System.Collections.Generic;
using System.Text;

namespace APIClient.Ticket.Admin.Models
{
    public partial class ClientRequest
    {
        public partial class TicketAPIsAdmin
        {
            public class ScheduleGetList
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

            public class ScheduleGetById { public int ScheduleId { get; set; } }

            public class ScheduleGetCalendar
            {
                public int Year { get; set; }
                public int Month { get; set; }
                public int? ShowID { get; set; }
                public int? HallId { get; set; }
                public string? Status { get; set; }
            }

            public class ScheduleGetPriceHistory
            {
                public int ScheduleId { get; set; }
                public string LogType { get; set; } = "ALL";
            }

            public class ScheduleInsert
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

            public class ScheduleUpdate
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

            public class ScheduleCancel
            {
                public int ScheduleId { get; set; }
                public string CancelReason { get; set; }
                public string ModifiedBy { get; set; }
            }

            public class ScheduleChangeStatus
            {
                public int ScheduleID { get; set; }
                public string Status { get; set; }
                public string CancelReason { get; set; }
                public string ModifiedBy { get; set; }
            }

            public class ScheduleDelete
            {
                public int ScheduleId { get; set; }
                public string ModifiedBy { get; set; }
            }

            public class ScheduleLockSeats
            {
                public int ScheduleId { get; set; }
                public string SeatIdsJson { get; set; }
                public string LockReason { get; set; }
                public string LockedBy { get; set; }
            }

            public class ScheduleUnlockSeats
            {
                public int ScheduleId { get; set; }
                public string SeatIdsJson { get; set; }
                public string UnlockedBy { get; set; }
            }

            public class ScheduleSetPrice
            {
                public int ScheduleId { get; set; }
                public string PriceJson { get; set; }
                public string DynamicRuleIdsJson { get; set; }
                public string ModifiedBy { get; set; }
            }

            public class ScheduleGetSeatMapJson
            {
                public int ScheduleId { get; set; }
            }

            public class ScheduleGetItemsForSale
            {
                public int ScheduleId { get; set; }
            }
        }
    }
}
