using System;
using System.Collections.Generic;

namespace DataAccess.Ticket.DTO
{
    public class VoucherDto
    {
        public string STT { get; set; } = string.Empty;
        public long VoucherID { get; set; }
        public string VoucherName { get; set; } = string.Empty;
        public string VoucherCode { get; set; } = string.Empty;
        public string TimeRangeDisplay { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string DiscountTypeLabel { get; set; } = string.Empty;
        public string DiscountType { get; set; } = string.Empty;
        public long DiscountValue { get; set; }
        public string DiscountValueDisplay { get; set; } = string.Empty;
        public long? MinOrderAmount { get; set; }
        public long? MaxDiscountAmount { get; set; }
        public string MaxDiscountAmountDisplay { get; set; } = string.Empty;
        public int UsageCount { get; set; }
        public int TotalQuantity { get; set; }
        public string UsageDisplay { get; set; } = string.Empty;
        public int? DailyLimit { get; set; }
        public string DailyLimitDisplay { get; set; } = string.Empty;
        public int? MaxUsagePerUser { get; set; }
        public string ApplicableSchedules { get; set; } = string.Empty;
        public string? TargetAudienceJson { get; set; }
        public string TargetAudience { get; set; } = string.Empty;
        public string TargetAudienceLabel { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string StatusLabel { get; set; } = string.Empty;
        public byte IsVisible { get; set; }
        public string Description { get; set; } = string.Empty;
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
        public string CanEdit { get; set; } = string.Empty;
        public string CanViewStats { get; set; } = string.Empty;
        public string CanChangeStatus { get; set; } = string.Empty;
        public string CanDelete { get; set; } = string.Empty;
        public string CanStop { get; set; } = string.Empty;
    }

    public class VoucherDetailDto
    {
        public long VoucherID { get; set; }
        public string VoucherCode { get; set; } = string.Empty;
        public string VoucherName { get; set; } = string.Empty;
        public string DiscountType { get; set; } = string.Empty;
        public long DiscountValue { get; set; }
        public long? MaxDiscountAmount { get; set; }
        public long? MinOrderAmount { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? StartTimeOfDay { get; set; }
        public DateTime? EndDate { get; set; }
        public DateTime? EndTimeOfDay { get; set; }
        public int? DailyLimit { get; set; }
        public int TotalQuantity { get; set; }
        public int UsageCount { get; set; }
        public int? MaxUsagePerUser { get; set; }
        public int? MaxUsagePerUserDaily { get; set; }
        public string ApplicableSchedules { get; set; } = string.Empty;
        public string TargetAudience { get; set; } = string.Empty;
        public string? TargetAudienceJson { get; set; }
        public string? ExcludedAudienceJson { get; set; }
        public string? TimeSlotsJson { get; set; }
        public byte IsActive { get; set; }
        public string Status { get; set; } = string.Empty;
        public byte IsVisible { get; set; }
        public string Description { get; set; } = string.Empty;
        public string TargetAudienceLabel { get; set; } = string.Empty;
        public int TotalIncludeMembers { get; set; }
        public int TotalExcludeMembers { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
    }

    public class VoucherUsageDto
    {
        public string STT { get; set; } = string.Empty;
        public long VoucherUsageID { get; set; }
        public string UsedAtDisplay { get; set; } = string.Empty;
        public DateTime UsedAt { get; set; }
        public string TransCode_Gateway { get; set; } = string.Empty;
        public string OrderCode { get; set; } = string.Empty;
        public long? OrderID { get; set; }
        public string? WebOrderId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerAccountDisplay { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public string ShowSchedule { get; set; } = string.Empty;
        public string ShowName { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public decimal TotalAmount { get; set; }
        public string TotalAmountDisplay { get; set; } = string.Empty;
        public decimal DiscountAmount { get; set; }
        public string DiscountAmountDisplay { get; set; } = string.Empty;
        public string VoucherCode { get; set; } = string.Empty;
        public string VoucherName { get; set; } = string.Empty;
        public string OrderStatus { get; set; } = string.Empty;
        public string OrderStatusLabel { get; set; } = string.Empty;
        public string CreatedBy { get; set; } = string.Empty;
    }

    public class VoucherStatsDto
    {
        public long VoucherID { get; set; }
        public string VoucherCode { get; set; } = string.Empty;
        public string VoucherName { get; set; } = string.Empty;
        public int UsedQuantity { get; set; }
        public int TotalQuantity { get; set; }
        public string UsedQuantityDisplay { get; set; } = string.Empty;
        public int DistinctUsersCount { get; set; }
        public int TransactionCount { get; set; }
        public decimal TotalTransactionAmount { get; set; }
        public string TotalTransactionAmountDisplay { get; set; } = string.Empty;
        public decimal TotalDiscountAmount { get; set; }
        public string TotalDiscountAmountDisplay { get; set; } = string.Empty;
    }

    public class VoucherGetListResponse : BaseActionResponse
    {
        public List<VoucherDto> Vouchers { get; set; } = new List<VoucherDto>();
        public int TotalRecords { get; set; }
    }

    public class VoucherGetByIdResponse : BaseActionResponse
    {
        public VoucherDetailDto Data { get; set; } = new VoucherDetailDto();
    }

    public class VoucherGetUsageHistoryResponse : BaseActionResponse
    {
        public VoucherStatsDto Stats { get; set; } = new VoucherStatsDto();
        public List<VoucherUsageDto> Usages { get; set; } = new List<VoucherUsageDto>();
        public int TotalRecords { get; set; }
    }

    public class VoucherAudienceMemberDto
    {
        public string STT { get; set; } = string.Empty;
        public long MemberID { get; set; }
        public long VoucherID { get; set; }
        public string MemberType { get; set; } = string.Empty;
        public string MemberTypeLabel { get; set; } = string.Empty;
        public string AccountIdentifier { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class VoucherGetAudienceMembersResponse : BaseActionResponse
    {
        public int TotalRecords { get; set; }
        public List<VoucherAudienceMemberDto> Members { get; set; } = new List<VoucherAudienceMemberDto>();
    }
}
