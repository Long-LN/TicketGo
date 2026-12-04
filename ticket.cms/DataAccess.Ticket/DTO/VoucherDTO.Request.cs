using System;

namespace DataAccess.Ticket.DTO
{
    public class VoucherChangeStatusRequest
    {
        public long VoucherID { get; set; }
        public string Status { get; set; } = string.Empty;
        public string UpdatedBy { get; set; } = string.Empty;
    }

    public class VoucherDeleteRequest
    {
        public long VoucherID { get; set; }
        public string DeletedBy { get; set; } = string.Empty;
    }

    public class VoucherToggleVisibleRequest
    {
        public long VoucherID { get; set; }
        public byte? IsVisible { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;
    }

    public class VoucherGetListRequest
    {
        public string Keyword { get; set; } = string.Empty;
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string DiscountType { get; set; } = "ALL";
        public string Status { get; set; } = "ALL";
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class VoucherGetByIdRequest
    {
        public long VoucherID { get; set; }
    }

    public class VoucherGetUsageHistoryRequest
    {
        public long? VoucherID { get; set; }
        public string Keyword { get; set; } = string.Empty;
        public string OrderStatus { get; set; } = "ALL";
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class VoucherSaveRequest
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

    public class VoucherGetAudienceMembersRequest
    {
        public long VoucherID { get; set; }
        public string MemberType { get; set; } = "ALL";
        public string Keyword { get; set; } = string.Empty;
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
