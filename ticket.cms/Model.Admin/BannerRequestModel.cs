using System.ComponentModel.DataAnnotations;
using Lib.Utils;
using Lib.Utils.Models;

namespace Model.Admin
{
    public static class BannerContractValues
    {
        public const string Home = "HOME";
        public const string About = "ABOUT";
        public const string ArtProducts = "ART_PRODUCTS";
        public const string Services = "SERVICES";
        public const string News = "NEWS";
        public const string Active = "ACTIVE";
        public const string Hidden = "HIDDEN";
        public const string Image = "IMAGE";
        public const string Video = "VIDEO";
    }

    public class BannerGetList_RequestData : RequestData
    {
        [StringLength(100, ErrorMessage = "Từ khóa không được vượt quá 100 ký tự.")]
        public string? Keyword { get; set; }

        [RegularExpression("^(HOME|ABOUT|ART_PRODUCTS|SERVICES|NEWS)$", ErrorMessage = "Danh mục banner không hợp lệ.")]
        public string? CategoryCode { get; set; }

        [RegularExpression("^(IMAGE|VIDEO)$", ErrorMessage = "Loại banner không hợp lệ.")]
        public string? BannerType { get; set; }

        [RegularExpression("^(ACTIVE|HIDDEN|ALL)$", ErrorMessage = "Trạng thái lọc không hợp lệ.")]
        public string? Status { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Số trang phải từ 1 trở lên.")]
        public int PageIndex { get; set; } = 1;

        [Range(1, 100, ErrorMessage = "Số bản ghi mỗi trang phải từ 1 đến 100.")]
        public int PageSize { get; set; } = 20;
    }

    public class BannerGetDetail_RequestData : RequestData
    {
        [Range(1, int.MaxValue, ErrorMessage = "Mã banner không hợp lệ.")]
        public int BannerID { get; set; }
    }

    public class BannerInsert_RequestData : RequestData, IValidatableObject
    {
        [Required(ErrorMessage = "Danh mục banner không được để trống.")]
        [RegularExpression("^(HOME|ABOUT|ART_PRODUCTS|SERVICES|NEWS)$", ErrorMessage = "Danh mục banner không hợp lệ.")]
        public string CategoryCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tên banner không được để trống.")]
        [StringLength(200, ErrorMessage = "Tên banner không được vượt quá 200 ký tự.")]
        public string BannerName { get; set; } = string.Empty;

        [StringLength(255, ErrorMessage = "Tiêu đề không được vượt quá 255 ký tự.")]
        public string? Title { get; set; }

        [Required(ErrorMessage = "Loại banner không được để trống.")]
        [RegularExpression("^(IMAGE|VIDEO)$", ErrorMessage = "Loại banner không hợp lệ.")]
        public string BannerType { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Vị trí banner phải từ 1 trở lên.")]
        public int Position { get; set; }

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

        [Required(ErrorMessage = "Người tạo không được để trống.")]
        [StringLength(50, ErrorMessage = "Tên người tạo không được vượt quá 50 ký tự.")]
        public string CreatedBy { get; set; } = string.Empty;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            return BannerRequestValidation.ValidateUrls(BannerType, ImageUrl, VideoUrl, RedirectUrl, ButtonUrl,
                requireMediaUrl: true);
        }
    }

    public class BannerUpdate_RequestData : RequestData, IValidatableObject
    {
        [Range(1, int.MaxValue, ErrorMessage = "Mã banner không hợp lệ.")]
        public int BannerID { get; set; }

        [StringLength(200, ErrorMessage = "Tên banner không được vượt quá 200 ký tự.")]
        public string? BannerName { get; set; }

        [StringLength(255, ErrorMessage = "Tiêu đề không được vượt quá 255 ký tự.")]
        public string? Title { get; set; }

        [RegularExpression("^(IMAGE|VIDEO)$", ErrorMessage = "Loại banner không hợp lệ.")]
        public string? BannerType { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Vị trí banner phải từ 1 trở lên.")]
        public int? Position { get; set; }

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

        [Required(ErrorMessage = "Người cập nhật không được để trống.")]
        [StringLength(50, ErrorMessage = "Tên người cập nhật không được vượt quá 50 ký tự.")]
        public string UpdatedBy { get; set; } = string.Empty;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            return BannerRequestValidation.ValidateUrls(BannerType, ImageUrl, VideoUrl, RedirectUrl, ButtonUrl,
                requireMediaUrl: false);
        }
    }

    public class BannerDelete_RequestData : RequestData
    {
        [Range(1, int.MaxValue, ErrorMessage = "Mã banner không hợp lệ.")]
        public int BannerID { get; set; }

        [Required(ErrorMessage = "Người xóa không được để trống.")]
        [StringLength(50, ErrorMessage = "Tên người xóa không được vượt quá 50 ký tự.")]
        public string DeletedBy { get; set; } = string.Empty;
    }

    public class BannerToggleStatus_RequestData : RequestData
    {
        [Range(1, int.MaxValue, ErrorMessage = "Mã banner không hợp lệ.")]
        public int BannerID { get; set; }

        [Required(ErrorMessage = "Người cập nhật không được để trống.")]
        [StringLength(50, ErrorMessage = "Tên người cập nhật không được vượt quá 50 ký tự.")]
        public string UpdatedBy { get; set; } = string.Empty;
    }

    internal static class BannerRequestValidation
    {
        public static IEnumerable<ValidationResult> ValidateUrls(string? bannerType, string? imageUrl,
            string? videoUrl, string? redirectUrl, string? buttonUrl, bool requireMediaUrl = true)
        {
            if (requireMediaUrl && string.Equals(bannerType, BannerContractValues.Image, StringComparison.OrdinalIgnoreCase) &&
                string.IsNullOrWhiteSpace(imageUrl))
            {
                yield return new ValidationResult(
                    "ImageUrl không được để trống khi BannerType là IMAGE.",
                    new[] { nameof(BannerInsert_RequestData.ImageUrl) });
            }

            if (requireMediaUrl && string.Equals(bannerType, BannerContractValues.Video, StringComparison.OrdinalIgnoreCase) &&
                string.IsNullOrWhiteSpace(videoUrl))
            {
                yield return new ValidationResult(
                    "VideoUrl không được để trống khi BannerType là VIDEO.",
                    new[] { nameof(BannerInsert_RequestData.VideoUrl) });
            }

            if (!string.IsNullOrWhiteSpace(videoUrl) && !IsAbsoluteHttpsUrl(videoUrl))
            {
                yield return new ValidationResult(
                    "VideoUrl phải là URL HTTPS tuyệt đối hợp lệ.",
                    new[] { nameof(BannerInsert_RequestData.VideoUrl) });
            }

            if (!string.IsNullOrWhiteSpace(redirectUrl) && !ContentSecurity.IsSafeRedirectUrl(redirectUrl))
            {
                yield return new ValidationResult(
                    "RedirectUrl phải là đường dẫn nội bộ bắt đầu bằng một dấu '/' hoặc URL HTTPS tuyệt đối.",
                    new[] { nameof(BannerInsert_RequestData.RedirectUrl) });
            }

            if (!string.IsNullOrWhiteSpace(buttonUrl) && !ContentSecurity.IsSafeRedirectUrl(buttonUrl))
            {
                yield return new ValidationResult(
                    "ButtonUrl phải là đường dẫn nội bộ bắt đầu bằng một dấu '/' hoặc URL HTTPS tuyệt đối.",
                    new[] { nameof(BannerInsert_RequestData.ButtonUrl) });
            }
        }

        private static bool IsAbsoluteHttpsUrl(string value)
        {
            return Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) &&
                uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
        }

    }
}
