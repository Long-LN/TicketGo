using System;
using System.ComponentModel.DataAnnotations;

namespace Model.Admin
{
    public class VoucherChangeStatusRequestModel
    {
        [Required(ErrorMessage = "VoucherID is required")]
        [Range(1, long.MaxValue, ErrorMessage = "Invalid VoucherID")]
        public long VoucherID { get; set; }

        public string Status { get; set; } = string.Empty;
        public string UserAction { get; set; } = string.Empty;
    }

    public class VoucherDeleteRequestModel
    {
        [Required(ErrorMessage = "VoucherID is required")]
        [Range(1, long.MaxValue, ErrorMessage = "Invalid VoucherID")]
        public long VoucherID { get; set; }
        public string UserAction { get; set; } = string.Empty;
    }

    public class VoucherToggleVisibleRequestModel
    {
        [Required(ErrorMessage = "VoucherID is required")]
        [Range(1, long.MaxValue, ErrorMessage = "Invalid VoucherID")]
        public long VoucherID { get; set; }

        public byte? IsVisible { get; set; }
        public string UserAction { get; set; } = string.Empty;
    }

    public class VoucherGetListRequestModel
    {
        public string? Keyword { get; set; } = string.Empty;
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? DiscountType { get; set; } = "ALL";
        public string? Status { get; set; } = "ALL";
        
        [Range(1, int.MaxValue)]
        public int PageIndex { get; set; } = 1;

        [Range(1, 1000)]
        public int PageSize { get; set; } = 20;
    }

    public class VoucherGetByIdRequestModel
    {
        [Required(ErrorMessage = "VoucherID is required")]
        [Range(1, long.MaxValue, ErrorMessage = "Invalid VoucherID")]
        public long VoucherID { get; set; }
    }

    public class VoucherGetUsageHistoryRequestModel
    {
        public long? VoucherID { get; set; }
        public string? Keyword { get; set; } = string.Empty;
        public string? OrderStatus { get; set; } = "ALL";
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        [Range(1, int.MaxValue)]
        public int PageIndex { get; set; } = 1;

        [Range(1, 1000)]
        public int PageSize { get; set; } = 20;
    }

    public class VoucherSaveRequestModel
    {
        public long VoucherID { get; set; }

        [Required(ErrorMessage = "VoucherCode is required")]
        [StringLength(50, ErrorMessage = "VoucherCode length must be between 1 and 50 characters", MinimumLength = 1)]
        public string VoucherCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "VoucherName is required")]
        [StringLength(255, ErrorMessage = "VoucherName length must be between 1 and 255 characters", MinimumLength = 1)]
        public string VoucherName { get; set; } = string.Empty;

        [Required(ErrorMessage = "DiscountType is required")]
        [RegularExpression("^(PERCENT|FIXED_AMOUNT)$", ErrorMessage = "DiscountType must be PERCENT or FIXED_AMOUNT")]
        public string DiscountType { get; set; } = string.Empty;

        [Range(1, long.MaxValue, ErrorMessage = "DiscountValue must be greater than 0")]
        public long DiscountValue { get; set; }

        public long? MaxDiscountAmount { get; set; }
        
        public long? MinOrderAmount { get; set; }

        [Required(ErrorMessage = "StartTime is required")]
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
        
        public string? ApplicableSchedules { get; set; } = string.Empty;
        
        public byte? IsActive { get; set; }
        
        public byte? IsVisible { get; set; }
        
        public string? Description { get; set; } = string.Empty;
        public string UserAction { get; set; } = string.Empty;
    }

    public class VoucherGetAudienceMembersRequestModel
    {
        [Required(ErrorMessage = "VoucherID is required")]
        [Range(1, long.MaxValue, ErrorMessage = "Invalid VoucherID")]
        public long VoucherID { get; set; }
        public string MemberType { get; set; } = "ALL";
        public string? Keyword { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int PageIndex { get; set; } = 1;

        [Range(1, 1000)]
        public int PageSize { get; set; } = 20;
    }
}
