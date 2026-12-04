using System.ComponentModel.DataAnnotations;
using Lib.Utils;
using Lib.Utils.Models;

namespace Model.Admin;

public sealed class SiteServiceGetList_RequestData : RequestData
{
    [StringLength(100, ErrorMessage = "Từ khóa không được vượt quá 100 ký tự.")]
    public string? Keyword { get; set; }

    [StringLength(50, ErrorMessage = "Loại hành động lọc không được vượt quá 50 ký tự.")]
    [RegularExpression("^(CONSULT_FORM|LINK_URL|HOTLINE|ZALO|ALL)$", ErrorMessage = "Loại hành động lọc không hợp lệ.")]
    public string? ActionType { get; set; }

    [RegularExpression("^(ACTIVE|HIDDEN|ALL)$", ErrorMessage = "Trạng thái lọc không hợp lệ.")]
    public string? Status { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Số trang phải từ 1 trở lên.")]
    public int PageIndex { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "Số bản ghi mỗi trang phải từ 1 đến 100.")]
    public int PageSize { get; set; } = 20;
}

public sealed class SiteServiceGetById_RequestData : RequestData
{
    [Range(1, int.MaxValue, ErrorMessage = "Mã dịch vụ không hợp lệ.")]
    public int ServiceId { get; set; }
}

public abstract class SiteServiceSave_RequestData : RequestData, IValidatableObject
{
    [StringLength(255, ErrorMessage = "Đường dẫn icon không được vượt quá 255 ký tự.")]
    public string? Icon { get; set; }

    [Required(ErrorMessage = "Tiêu đề dịch vụ không được để trống.")]
    [StringLength(200, ErrorMessage = "Tiêu đề dịch vụ không được vượt quá 200 ký tự.")]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Content { get; set; }

    public string? DetailContent { get; set; }

    [StringLength(500, ErrorMessage = "Link CTA không được vượt quá 500 ký tự.")]
    public string? LinkCta { get; set; }

    [StringLength(30, ErrorMessage = "Hotline không được vượt quá 30 ký tự.")]
    public string? Hotline { get; set; }

    [StringLength(30, ErrorMessage = "Zalo không được vượt quá 30 ký tự.")]
    public string? Zalo { get; set; }

    public bool HasRegister { get; set; } = true;

    [StringLength(50, ErrorMessage = "Loại hành động không được vượt quá 50 ký tự.")]
    [RegularExpression("^(CONSULT_FORM|LINK_URL|HOTLINE|ZALO)$", ErrorMessage = "Loại hành động không hợp lệ.")]
    public string? ActionType { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(LinkCta) && !ContentSecurity.IsSafeRedirectUrl(LinkCta))
        {
            yield return new ValidationResult("Link CTA phải là đường dẫn nội bộ hoặc URL HTTPS.", new[] { nameof(LinkCta) });
        }
    }
}

public sealed class SiteServiceInsert_RequestData : SiteServiceSave_RequestData
{
    [StringLength(50, ErrorMessage = "Tên người thực hiện không được vượt quá 50 ký tự.")]
    public string? CreatedBy { get; set; }

}

public sealed class SiteServiceUpdate_RequestData : SiteServiceSave_RequestData
{
    [StringLength(50, ErrorMessage = "Tên người thực hiện không được vượt quá 50 ký tự.")]
    public string? UpdatedBy { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Mã dịch vụ không hợp lệ.")]
    public int ServiceId { get; set; }
}

public sealed class SiteServiceDelete_RequestData : RequestData
{
    [StringLength(50, ErrorMessage = "Tên người thực hiện không được vượt quá 50 ký tự.")]
    public string? DeletedBy { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Mã dịch vụ không hợp lệ.")]
    public int ServiceId { get; set; }

}

public sealed class SiteServiceReorderItem
{
    [Range(1, int.MaxValue, ErrorMessage = "Mã dịch vụ không hợp lệ.")]
    public int ServiceId { get; set; }

    [Range(1, 10, ErrorMessage = "Vị trí hiển thị phải từ 1 đến 10.")]
    public int Position { get; set; }
}

public sealed class SiteServiceBatchReorder_RequestData : RequestData, IValidatableObject
{
    [StringLength(50, ErrorMessage = "Tên người thực hiện không được vượt quá 50 ký tự.")]
    public string? UpdatedBy { get; set; }

    [Required(ErrorMessage = "Danh sách sắp xếp dịch vụ không được để trống.")]
    public List<SiteServiceReorderItem> Items { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Items == null)
        {
            yield return new ValidationResult("Danh sách sắp xếp dịch vụ không được để trống.", new[] { nameof(Items) });
            yield break;
        }
        if (Items.Count is < 1 or > 10)
        {
            yield return new ValidationResult("Danh sách sắp xếp phải có từ 1 đến 10 dịch vụ.", new[] { nameof(Items) });
            yield break;
        }
        if (Items.Any(x => x == null))
        {
            yield return new ValidationResult("Danh sách sắp xếp chứa dịch vụ không hợp lệ.", new[] { nameof(Items) });
            yield break;
        }
        if (Items.Any(x => x.ServiceId <= 0))
        {
            yield return new ValidationResult("Mã dịch vụ không hợp lệ.", new[] { nameof(Items) });
        }
        if (Items.Any(x => x.Position is < 1 or > 10))
        {
            yield return new ValidationResult("Vị trí hiển thị phải từ 1 đến 10.", new[] { nameof(Items) });
        }
        if (Items.Select(x => x.ServiceId).Distinct().Count() != Items.Count)
        {
            yield return new ValidationResult("Mã dịch vụ trong danh sách sắp xếp không được trùng nhau.", new[] { nameof(Items) });
        }
        if (Items.Select(x => x.Position).Distinct().Count() != Items.Count)
        {
            yield return new ValidationResult("Vị trí trong danh sách sắp xếp không được trùng nhau.", new[] { nameof(Items) });
        }
    }
}

public sealed class SiteServiceInfo
{
    public int ServiceId { get; set; }
    public int? Position { get; set; }
    public string? Icon { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Content { get; set; }
    public string? DetailContent { get; set; }
    public string? LinkCta { get; set; }
    public string? Hotline { get; set; }
    public string? Zalo { get; set; }
    public bool HasRegister { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public string? UpdatedBy { get; set; }
}

public sealed class SiteServiceGetList_ResponseData
{
    public int TotalRecords { get; set; }
    public List<SiteServiceInfo> Services { get; set; } = new();
}

public sealed class SiteServiceGetById_ResponseData
{
    public SiteServiceInfo? ServiceInfo { get; set; }
}

public sealed class SiteServiceInsert_ResponseData
{
    public int NewServiceId { get; set; }
}
