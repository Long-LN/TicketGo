using System;
using System.Collections.Generic;

namespace APIClient.Ticket.Admin.Models
{
    public partial class ClientRequest
    {
        public partial class TicketAPIsAdmin
        {
            public class VoucherChangeStatus
            {
                public long VoucherID { get; set; }
                public string Status { get; set; } = string.Empty;
                public string UserAction { get; set; } = string.Empty;
            }

            public class VoucherDelete
            {
                public long VoucherID { get; set; }
                public string UserAction { get; set; } = string.Empty;
            }

            public class VoucherToggleVisible
            {
                public long VoucherID { get; set; }
                public byte? IsVisible { get; set; }
                public string UserAction { get; set; } = string.Empty;
            }

            public class VoucherGetList
            {
                public string? Keyword { get; set; }
                public DateTime? FromDate { get; set; }
                public DateTime? ToDate { get; set; }
                public string DiscountType { get; set; } = "ALL";
                public string Status { get; set; } = "ALL";
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 20;
            }

            public class VoucherGetById
            {
                public long VoucherID { get; set; }
            }

            public class VoucherGetUsageHistory
            {
                public long? VoucherID { get; set; }
                public string? Keyword { get; set; }
                public string OrderStatus { get; set; } = "ALL";
                public DateTime? FromDate { get; set; }
                public DateTime? ToDate { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 20;
            }

            public class VoucherSave
            {
                public long VoucherID { get; set; }
                public string VoucherCode { get; set; } = string.Empty;
                public string VoucherName { get; set; } = string.Empty;
                public string DiscountType { get; set; } = string.Empty;
                public long DiscountValue { get; set; }
                public long? MaxDiscountAmount { get; set; }
                public long? MinOrderAmount { get; set; }
                public DateTime StartTime { get; set; }
                public DateTime? EndTime { get; set; }
                public string? TimeSlotsJson { get; set; }
                public int? DailyLimit { get; set; }
                public int? MaxUsage { get; set; }
                public int? MaxUsagePerUser { get; set; }
                public int? MaxUsagePerUserDaily { get; set; }
                public string TargetAudience { get; set; } = string.Empty;
                public string? TargetAudienceJson { get; set; }
                public string? ExcludedAudienceJson { get; set; }
                public string ApplicableSchedules { get; set; } = string.Empty;
                public byte? IsActive { get; set; }
                public byte? IsVisible { get; set; }
                public string Description { get; set; } = string.Empty;
                public string UserAction { get; set; } = string.Empty;
            }

            public class VoucherGetAudienceMembers
            {
                public long VoucherID { get; set; }
                public string MemberType { get; set; } = "ALL";
                public string? Keyword { get; set; } = string.Empty;
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 20;
            }
        }
    }
}
