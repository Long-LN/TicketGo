using System.ComponentModel.DataAnnotations;
using Lib.Utils;
using Lib.Utils.Models;

namespace Model.Admin;

public sealed class BusinessSectorGetList_RequestData : RequestData
{
    [StringLength(100, ErrorMessage = "Từ khóa không được vượt quá 100 ký tự.")]
    public string? Keyword { get; set; }

    [RegularExpression("^(ACTIVE|HIDDEN|ALL)$", ErrorMessage = "Trạng thái lọc không hợp lệ.")]
    public string? Status { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Số trang phải từ 1 trở lên.")]
    public int PageIndex { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "Số bản ghi mỗi trang phải từ 1 đến 100.")]
    public int PageSize { get; set; } = 20;
}

public sealed class BusinessSectorGetById_RequestData : RequestData
{
    [Range(1, int.MaxValue, ErrorMessage = "Mã lĩnh vực hoạt động không hợp lệ.")]
    public int SectorId { get; set; }
}

public abstract class BusinessSectorSave_RequestData : RequestData, IValidatableObject
{
    [Range(1, 10, ErrorMessage = "Vị trí hiển thị phải từ 1 đến 10.")]
    public int? Position { get; set; }

    [StringLength(255, ErrorMessage = "Đường dẫn icon không được vượt quá 255 ký tự.")]
    public string? Icon { get; set; }

    [Required(ErrorMessage = "Tiêu đề lĩnh vực hoạt động không được để trống.")]
    [StringLength(100, ErrorMessage = "Tiêu đề không được vượt quá 100 ký tự.")]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    [StringLength(500, ErrorMessage = "Link CTA không được vượt quá 500 ký tự.")]
    public string? LinkCta { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(LinkCta) && !ContentSecurity.IsSafeRedirectUrl(LinkCta))
        {
            yield return new ValidationResult("Link CTA phải là đường dẫn nội bộ hoặc URL HTTPS.", new[] { nameof(LinkCta) });
        }
    }
}

public sealed class BusinessSectorInsert_RequestData : BusinessSectorSave_RequestData
{
    [StringLength(50, ErrorMessage = "Tên người thực hiện không được vượt quá 50 ký tự.")]
    public string? CreatedBy { get; set; }

}

public sealed class BusinessSectorUpdate_RequestData : BusinessSectorSave_RequestData
{
    [StringLength(50, ErrorMessage = "Tên người thực hiện không được vượt quá 50 ký tự.")]
    public string? UpdatedBy { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Mã lĩnh vực hoạt động không hợp lệ.")]
    public int SectorId { get; set; }
}

public sealed class BusinessSectorDelete_RequestData : RequestData
{
    [StringLength(50, ErrorMessage = "Tên người thực hiện không được vượt quá 50 ký tự.")]
    public string? DeletedBy { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Mã lĩnh vực hoạt động không hợp lệ.")]
    public int SectorId { get; set; }
}

public sealed class BusinessSectorInfo
{
    public int SectorId { get; set; }
    public int? Position { get; set; }
    public string? Icon { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? LinkCta { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public string? UpdatedBy { get; set; }
}

public sealed class BusinessSectorGetList_ResponseData
{
    public int TotalRecords { get; set; }
    public List<BusinessSectorInfo> Sectors { get; set; } = new();
}

public sealed class BusinessSectorGetById_ResponseData
{
    public BusinessSectorInfo? SectorInfo { get; set; }
}

public sealed class BusinessSectorInsert_ResponseData
{
    public int NewSectorId { get; set; }
}
