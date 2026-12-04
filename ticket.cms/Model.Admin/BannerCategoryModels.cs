using System.ComponentModel.DataAnnotations;
using Lib.Utils.Models;

namespace Model.Admin
{
    public class BannerCategoryList_RequestData : RequestData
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

    public class BannerCategoryAction_RequestData : RequestData
    {
        [Range(1, int.MaxValue, ErrorMessage = "Mã danh mục banner không hợp lệ.")]
        public int CategoryID { get; set; }
        [Required(ErrorMessage = "Người cập nhật không được để trống.")]
        [StringLength(50, ErrorMessage = "Tên người cập nhật không được vượt quá 50 ký tự.")]
        public string UpdatedBy { get; set; } = string.Empty;
    }

    public class BannerBatchItem_RequestData : IValidatableObject
    {
        [Range(0, int.MaxValue, ErrorMessage = "Mã banner không hợp lệ.")]
        public int BannerID { get; set; }
        [Required(ErrorMessage = "Tên banner không được để trống.")]
        [StringLength(200, ErrorMessage = "Tên banner không được vượt quá 200 ký tự.")]
        public string BannerName { get; set; } = string.Empty;

        [StringLength(255, ErrorMessage = "Tiêu đề không được vượt quá 255 ký tự.")]
        public string? Title { get; set; }
        [Required(ErrorMessage = "Loại banner không được để trống.")]
        [RegularExpression("^(IMAGE|VIDEO)$", ErrorMessage = "Loại banner không hợp lệ.")]
        public string BannerType { get; set; } = string.Empty;
        [StringLength(500, ErrorMessage = "Đường dẫn ảnh không được vượt quá 500 ký tự.")]
        public string? ImageUrl { get; set; }
        [StringLength(500, ErrorMessage = "Đường dẫn video không được vượt quá 500 ký tự.")]
        public string? VideoUrl { get; set; }
        [StringLength(2000, ErrorMessage = "Link chuyển hướng không được vượt quá 2000 ký tự.")]
        public string? RedirectUrl { get; set; }

        [StringLength(1000, ErrorMessage = "Đường dẫn nút không được vượt quá 1000 ký tự.")]
        public string? ButtonUrl { get; set; }
        [StringLength(255, ErrorMessage = "Slogan không được vượt quá 255 ký tự.")]
        public string? Slogan { get; set; }
        [StringLength(2000, ErrorMessage = "Mô tả không được vượt quá 2000 ký tự.")]
        public string? Description { get; set; }
        [StringLength(100, ErrorMessage = "Nhãn nút không được vượt quá 100 ký tự.")]
        public string? ButtonText { get; set; }
        [StringLength(500, ErrorMessage = "Chuỗi gradient không được vượt quá 500 ký tự.")]
        public string? BannerShape { get; set; }
        [StringLength(500, ErrorMessage = "Đường dẫn ảnh họa tiết không được vượt quá 500 ký tự.")]
        public string? PatternImageUrl { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            return BannerRequestValidation.ValidateUrls(BannerType, ImageUrl, VideoUrl, RedirectUrl, ButtonUrl);
        }
    }

    public class BannerBatchSave_RequestData : RequestData
    {
        [Required(ErrorMessage = "Danh mục banner không được để trống.")]
        [RegularExpression("^(HOME|ABOUT|ART_PRODUCTS|SERVICES|NEWS)$", ErrorMessage = "Danh mục banner không hợp lệ.")]
        public string CategoryCode { get; set; } = string.Empty;
        [RegularExpression("^(ACTIVE|HIDDEN)$", ErrorMessage = "Trạng thái danh mục không hợp lệ.")]
        public string? CategoryStatus { get; set; }
        [Required(ErrorMessage = "Danh sách banner không được để trống.")]
        [MaxLength(2000, ErrorMessage = "Danh sách banner không được vượt quá 2000 mục.")]
        public List<BannerBatchItem_RequestData> Banners { get; set; } = new();
        [Required(ErrorMessage = "Người cập nhật không được để trống.")]
        [StringLength(50, ErrorMessage = "Tên người cập nhật không được vượt quá 50 ký tự.")]
        public string UpdatedBy { get; set; } = string.Empty;
    }

    public class BannerCategoryInfo
    {
        public int CategoryID { get; set; }
        public string CategoryCode { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string? Icon { get; set; }
        public string? Description { get; set; }
        public string Status { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class BannerCategoryList_ResponseData
    {
        public int TotalRecords { get; set; }
        public List<BannerCategoryInfo> Categories { get; set; } = new();
    }

    public class BannerBatchSave_ResponseData
    {
        public int SavedCount { get; set; }
    }
}
