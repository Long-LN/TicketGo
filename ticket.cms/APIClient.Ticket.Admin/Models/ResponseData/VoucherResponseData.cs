using System;
using System.Collections.Generic;

namespace APIClient.Ticket.Admin.Models
{
    public partial class ClientResponse
    {
        public partial class TicketAPIsAdmin
        {
            public class VoucherViewModel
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

            public class VoucherDetailViewModel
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

            public class VoucherUsageViewModel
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

            public class VoucherStatsViewModel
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

            public class VoucherGetListResponse
            {
                public List<VoucherViewModel> Vouchers { get; set; } = new List<VoucherViewModel>();
                public int TotalRecords { get; set; }
            }

            public class VoucherGetByIdResponse
            {
                public VoucherDetailViewModel Data { get; set; } = new VoucherDetailViewModel();
            }

            public class VoucherGetUsageHistoryResponse
            {
                public VoucherStatsViewModel Stats { get; set; } = new VoucherStatsViewModel();
                public List<VoucherUsageViewModel> Usages { get; set; } = new List<VoucherUsageViewModel>();
                public int TotalRecords { get; set; }
            }

            public class VoucherAudienceMemberViewModel
            {
                public string STT { get; set; } = string.Empty;
                public long MemberID { get; set; }
                public long VoucherID { get; set; }
                public string MemberType { get; set; } = string.Empty;
                public string MemberTypeLabel { get; set; } = string.Empty;
                public string AccountIdentifier { get; set; } = string.Empty;
                public DateTime CreatedAt { get; set; }
            }

            public class VoucherGetAudienceMembersResponse
            {
                public int TotalRecords { get; set; }
                public List<VoucherAudienceMemberViewModel> Members { get; set; } = new List<VoucherAudienceMemberViewModel>();
            }
        }
    }
}
