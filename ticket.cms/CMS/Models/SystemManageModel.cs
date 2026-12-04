using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;
using System.ComponentModel.DataAnnotations;

namespace CMS.Models
{

    #region Sơ đồ rạp
    public class HallSeatType
    {
        public int HallSeatTypeId { get; set; }
        public int HallId { get; set; }
        public string SeatTypeName { get; set; }
        public decimal DefaultPrice { get; set; }
        public string Color { get; set; }
        public int SortOrder { get; set; }
        public int SeatCount { get; set; }
    }

    public class SeatMap
    {
        public int SeatId { get; set; }
        public string RowName { get; set; }
        public int SeatNumber { get; set; }
        public string SeatTypeName { get; set; }
        public int HallSeatTypeId { get; set; }
        public string Color { get; set; }
        public decimal? Pos_X { get; set; }
        public decimal? Pos_Y { get; set; }
        public decimal? Width { get; set; }
        public decimal? Height { get; set; }
    }

    public class SeatTypeCount
    {
        public string SeatTypeName { get; set; }
        public int SeatCount { get; set; }
    }

    public class SeatViewModel
    {
        public int STT { get; set; }
        public string Row { get; set; }
        public string Positon { get; set; }
        public string SeatType { get; set; }
        public int Pos_X { get; set; }
        public int Pos_Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public bool IsDuplicate { get; set; } // Thuộc tính mới
        public string ErrorMessage { get; set; } // Thông báo lỗi cụ thể
    }

    public class HallManageInsert_Req
    {
        public string? SaveKey { get; set; }
        public string? CoordinatesJson { get; set; }
        public int Capacity { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập quy mô rạp")]
        [StringLength(100, ErrorMessage = "Quy mô rạp không được vượt quá 100 ký tự")]
        public string? Scale { get; set; }
        public string? BackgroundImageUrl { get; set; }
        public IFormFile? BackgroundImage { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn địa điểm hợp lệ")]
        public int VenueId { get; set; }
        [Required(ErrorMessage = "Tên rạp không được để trống")]
        public string HallName { get; set; }
        public int TempHallId { get; set; }
        public string? Note { get; set; }
        [Required(ErrorMessage = "Danh sách loại ghế không được để trống")]
        public string SeatTypesJson { get; set; }
        [Required(ErrorMessage = "Danh sách ghế không được để trống")]
        public string SeatsJson { get; set; }
    }

    public class HallManageUpdate_Req
    {
        public string? SaveKey { get; set; }
        public string? CoordinatesJson { get; set; }
        public string? SeatMapEditIntentJson { get; set; }
        public int Capacity { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập quy mô rạp")]
        [StringLength(100, ErrorMessage = "Quy mô rạp không được vượt quá 100 ký tự")]
        public string? Scale { get; set; }
        public string? BackgroundImageUrl { get; set; }
        public IFormFile? BackgroundImage { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn địa điểm hợp lệ")]
        public int VenueId { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Rạp không tồn tại")]
        public int HallID { get; set; }
        public int TempHallId { get; set; }
        [Required(ErrorMessage = "Tên rạp không được để trống")]
        public string HallName { get; set; }
        public string? Note { get; set; }
        [Required(ErrorMessage = "Danh sách loại ghế không được để trống")]
        public string SeatTypesJson { get; set; }
        [Required(ErrorMessage = "Danh sách ghế không được để trống")]
        public string SeatsJson { get; set; }
    }
    #endregion

    #region Quản lý tin tức
    public class NewsCategoryModel
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string? SubTags { get; set; }
        public string Status { get; set; } = string.Empty;
        public bool IsProtect { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class NewsCategoryInsert_Req
    {
        [Required(ErrorMessage = "Tên chuyên mục không được để trống")]
        [StringLength(200, ErrorMessage = "Tên chuyên mục không được vượt quá 200 ký tự")]
        public string? CategoryName { get; set; }

        [StringLength(200, ErrorMessage = "Slug không được vượt quá 200 ký tự")]
        public string? Slug { get; set; }

        [StringLength(500, ErrorMessage = "Tag con không được vượt quá 500 ký tự")]
        public string? SubTags { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class NewsCategoryUpdate_Req
    {
        [Range(1, int.MaxValue, ErrorMessage = "Chuyên mục không tồn tại")]
        public int CategoryID { get; set; }

        [Required(ErrorMessage = "Tên chuyên mục không được để trống")]
        [StringLength(200, ErrorMessage = "Tên chuyên mục không được vượt quá 200 ký tự")]
        public string? CategoryName { get; set; }

        [StringLength(200, ErrorMessage = "Slug không được vượt quá 200 ký tự")]
        public string? Slug { get; set; }

        [StringLength(500, ErrorMessage = "Tag con không được vượt quá 500 ký tự")]
        public string? SubTags { get; set; }
    }

    public class NewsArticleInsert_Req
    {
        [Required(ErrorMessage = "Tiêu đề không được để trống")]
        [StringLength(300, ErrorMessage = "Tiêu đề không được vượt quá 300 ký tự")]
        public string Title { get; set; } = string.Empty;
        [StringLength(100, ErrorMessage = "Tag con không được vượt quá 100 ký tự")]
        public string? SubTag { get; set; }
        [Required(ErrorMessage = "Mô tả tóm tắt không được để trống")]
        [StringLength(500, ErrorMessage = "Mô tả không được vượt quá 500 ký tự")]
        public string Description { get; set; } = string.Empty;
        [Required(ErrorMessage = "Vui lòng chọn chuyên mục")]
        [Range(1, int.MaxValue, ErrorMessage = "Chuyên mục không hợp lệ")]
        public int CategoryID { get; set; }
        [Required(ErrorMessage = "Vui lòng chọn ảnh bìa bài viết")]
        [StringLength(500, ErrorMessage = "Đường dẫn ảnh không được vượt quá 500 ký tự")]
        public string ThumbnailUrl { get; set; } = string.Empty;
        [Required(ErrorMessage = "Nội dung chi tiết bài viết không được để trống")]
        public string ContentHTML { get; set; } = string.Empty;
        [Required(ErrorMessage = "Vui lòng chọn ngày đăng.")]
        public string? PublishAt { get; set; }
        [RegularExpression("^(ACTIVE|HIDDEN)$", ErrorMessage = "Trạng thái không hợp lệ")]
        public string? Status { get; set; }
        [StringLength(300, ErrorMessage = "Slug không được vượt quá 300 ký tự")]
        public string? Slug { get; set; }
        [StringLength(160)]
        public string? SeoTitle { get; set; }
        [StringLength(300)]
        public string? SeoDescription { get; set; }
        [StringLength(500)]
        public string? SeoKeyword { get; set; }
        [StringLength(500)]
        public string? SeoImage { get; set; } = null;
    }

    public class NewsArticleUpdate_Req
    {
        [Range(1, int.MaxValue, ErrorMessage = "Tin tức không tồn tại")]
        public int ArticleID { get; set; }
        [Required(ErrorMessage = "Tiêu đề không được để trống")]
        [StringLength(300, ErrorMessage = "Tiêu đề không được vượt quá 300 ký tự")]
        public string? Title { get; set; }
        [StringLength(100, ErrorMessage = "Tag con không được vượt quá 100 ký tự")]
        public string? SubTag { get; set; }
        [Required(ErrorMessage = "Mô tả tóm tắt không được để trống")]
        [StringLength(500, ErrorMessage = "Mô tả không được vượt quá 500 ký tự")]
        public string? Description { get; set; }
        [Required(ErrorMessage = "Vui lòng chọn chuyên mục")]
        [Range(1, int.MaxValue, ErrorMessage = "Chuyên mục không hợp lệ")]
        public int? CategoryID { get; set; }
        [Required(ErrorMessage = "Vui lòng chọn ảnh bìa bài viết")]
        [StringLength(500, ErrorMessage = "Đường dẫn ảnh không được vượt quá 500 ký tự")]
        public string? ThumbnailUrl { get; set; }
        [Required(ErrorMessage = "Nội dung chi tiết bài viết không được để trống")]
        public string? ContentHTML { get; set; }
        [Required(ErrorMessage = "Vui lòng chọn ngày đăng.")]
        public string? PublishAt { get; set; }
        [RegularExpression("^(ACTIVE|HIDDEN)$", ErrorMessage = "Trạng thái không hợp lệ")]
        public string? Status { get; set; }
        [StringLength(300, ErrorMessage = "Slug không được vượt quá 300 ký tự")]
        public string? Slug { get; set; }
        [StringLength(160)]
        public string? SeoTitle { get; set; }
        [StringLength(300)]
        public string? SeoDescription { get; set; }
        [StringLength(500)]
        public string? SeoKeyword { get; set; }
        [StringLength(500)]
        public string? SeoImage { get; set; } = null;
    }
    #endregion


    #region Quản lý banner
    public class BannerInsert_Req
    {
        [Required(ErrorMessage = "Danh mục / Trang không được để trống")]
        [RegularExpression("^(HOME|ABOUT|ART_PRODUCTS|SERVICES|NEWS)$", ErrorMessage = "Danh mục / Trang không hợp lệ")]
        public string CategoryCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tên banner không được để trống")]
        [StringLength(200, ErrorMessage = "Tên banner không được vượt quá 200 ký tự.")]
        public string BannerName { get; set; } = string.Empty;

        [StringLength(255, ErrorMessage = "Tiêu đề không được vượt quá 255 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? Title { get; set; }

        [Range(1, 8, ErrorMessage = "Bạn chưa chọn vị trí banner")]
        public int Position { get; set; }

        [Required(ErrorMessage = "Ảnh banner không được để trống")]
        [StringLength(500, ErrorMessage = "Đường dẫn ảnh banner không được vượt quá 500 ký tự.")]
        public string? ImageUrl { get; set; }

        [StringLength(2000, ErrorMessage = "Link chuyển hướng không được vượt quá 2000 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? RedirectUrl { get; set; }

        [StringLength(1000, ErrorMessage = "Đường dẫn nút không được vượt quá 1000 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? ButtonUrl { get; set; }
        [StringLength(255, ErrorMessage = "Slogan không được vượt quá 255 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? Slogan { get; set; }
        [StringLength(2000, ErrorMessage = "Mô tả không được vượt quá 2000 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? Description { get; set; }
        [StringLength(100, ErrorMessage = "Nhãn nút không được vượt quá 100 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? ButtonText { get; set; }
        [StringLength(500, ErrorMessage = "Chuỗi gradient không được vượt quá 500 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? BannerShape { get; set; }
        [StringLength(500, ErrorMessage = "Đường dẫn ảnh họa tiết không được vượt quá 500 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? PatternImageUrl { get; set; }
    }

    public class BannerUpdate_Req
    {
        [Range(1, int.MaxValue, ErrorMessage = "Banner không tồn tại")]
        public int BannerID { get; set; }

        [Required(ErrorMessage = "Tên banner không được để trống")]
        [StringLength(200, ErrorMessage = "Tên banner không được vượt quá 200 ký tự.")]
        public string BannerName { get; set; } = string.Empty;

        [StringLength(255, ErrorMessage = "Tiêu đề không được vượt quá 255 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? Title { get; set; }

        [Range(1, 8, ErrorMessage = "Bạn chưa chọn vị trí banner")]
        public int Position { get; set; }

        [Required(ErrorMessage = "Ảnh banner không được để trống")]
        [StringLength(500, ErrorMessage = "Đường dẫn ảnh banner không được vượt quá 500 ký tự.")]
        public string? ImageUrl { get; set; }

        [StringLength(2000, ErrorMessage = "Link chuyển hướng không được vượt quá 2000 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? RedirectUrl { get; set; }

        [StringLength(1000, ErrorMessage = "Đường dẫn nút không được vượt quá 1000 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? ButtonUrl { get; set; }
        [StringLength(255, ErrorMessage = "Slogan không được vượt quá 255 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? Slogan { get; set; }
        [StringLength(2000, ErrorMessage = "Mô tả không được vượt quá 2000 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? Description { get; set; }
        [StringLength(100, ErrorMessage = "Nhãn nút không được vượt quá 100 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? ButtonText { get; set; }
        [StringLength(500, ErrorMessage = "Chuỗi gradient không được vượt quá 500 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? BannerShape { get; set; }
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        [StringLength(500, ErrorMessage = "Đường dẫn ảnh họa tiết không được vượt quá 500 ký tự.")]
        public string? PatternImageUrl { get; set; }
    }

    public class BannerBatchItem_Req
    {
        [Range(0, int.MaxValue, ErrorMessage = "Mã banner không hợp lệ.")]
        public int BannerID { get; set; }
        [Required(ErrorMessage = "Tên banner không được để trống")]
        [StringLength(200, ErrorMessage = "Tên banner không được vượt quá 200 ký tự.")]
        public string BannerName { get; set; } = string.Empty;

        [StringLength(255, ErrorMessage = "Tiêu đề không được vượt quá 255 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? Title { get; set; }
        [Required(ErrorMessage = "Ảnh banner không được để trống")]
        [StringLength(500, ErrorMessage = "Đường dẫn ảnh banner không được vượt quá 500 ký tự.")]
        public string ImageUrl { get; set; } = string.Empty;
        [StringLength(2000, ErrorMessage = "Link chuyển hướng không được vượt quá 2000 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? RedirectUrl { get; set; }

        [StringLength(1000, ErrorMessage = "Đường dẫn nút không được vượt quá 1000 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? ButtonUrl { get; set; }
        [StringLength(255, ErrorMessage = "Slogan không được vượt quá 255 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? Slogan { get; set; }
        [StringLength(2000, ErrorMessage = "Mô tả không được vượt quá 2000 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? Description { get; set; }
        [StringLength(100, ErrorMessage = "Nhãn nút không được vượt quá 100 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? ButtonText { get; set; }
        [StringLength(500, ErrorMessage = "Chuỗi gradient không được vượt quá 500 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? BannerShape { get; set; }
        [StringLength(500, ErrorMessage = "Đường dẫn ảnh họa tiết không được vượt quá 500 ký tự.")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string? PatternImageUrl { get; set; }
    }

    public class BannerBatchSave_Req
    {
        [Required(ErrorMessage = "Phiên bản danh mục banner không được để trống.")]
        [RegularExpression("^[A-F0-9]{64}$", ErrorMessage = "Phiên bản danh mục banner không hợp lệ.")]
        public string ExpectedRevision { get; set; } = string.Empty;
        [Required(ErrorMessage = "Danh mục banner không được để trống.")]
        [RegularExpression("^(HOME|ABOUT|ART_PRODUCTS|SERVICES|NEWS)$", ErrorMessage = "Danh mục banner không hợp lệ.")]
        public string CategoryCode { get; set; } = string.Empty;
        [Required(ErrorMessage = "Trạng thái danh mục không được để trống.")]
        [RegularExpression("^(ACTIVE|HIDDEN)$", ErrorMessage = "Trạng thái danh mục không hợp lệ.")]
        public string CategoryStatus { get; set; } = string.Empty;
        [Required(ErrorMessage = "Danh sách banner không được để trống.")]
        [MaxLength(100, ErrorMessage = "Danh sách banner không được vượt quá 100 mục.")]
        public List<BannerBatchItem_Req> Banners { get; set; } = new();
    }
    #endregion

    #region Quản lý bộ máy nhân sự
    public class StaffInsert_Req
    {
        [Required(ErrorMessage = "Họ và tên không được để trống")]
        [StringLength(100, ErrorMessage = "Họ và tên tối đa 100 ký tự")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Chức vụ không được để trống")]
        [StringLength(100, ErrorMessage = "Chức vụ tối đa 100 ký tự")]
        public string Title { get; set; } = string.Empty;

        [Range(1, 100, ErrorMessage = "Bạn chưa chọn vị trí")]
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Đường dẫn ảnh chân dung vừa upload, để trống nếu không có
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Thông tin / tiểu sử tóm tắt, tối đa 2000 ký tự
        /// </summary>
        [StringLength(2000, ErrorMessage = "Thông tin / tiểu sử tối đa 2000 ký tự")]
        public string? Description { get; set; }
    }

    public class StaffUpdate_Req
    {
        [Range(1, int.MaxValue, ErrorMessage = "Nhân sự không tồn tại")]
        public int StaffID { get; set; }

        [Required(ErrorMessage = "Họ và tên không được để trống")]
        [StringLength(100, ErrorMessage = "Họ và tên tối đa 100 ký tự")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Chức vụ không được để trống")]
        [StringLength(100, ErrorMessage = "Chức vụ tối đa 100 ký tự")]
        public string Title { get; set; } = string.Empty;

        [Range(1, 100, ErrorMessage = "Bạn chưa chọn vị trí")]
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Đường dẫn ảnh hiện tại hoặc ảnh mới upload, để trống nếu không có
        /// </summary>
        public string? AvatarUrl { get; set; }

        /// <summary>
        /// Thông tin / tiểu sử tóm tắt, tối đa 2000 ký tự; để trống để xóa trắng
        /// </summary>
        [StringLength(2000, ErrorMessage = "Thông tin / tiểu sử tối đa 2000 ký tự")]
        public string? Description { get; set; }
    }
    #endregion

    #region Quản lý đối tác tài trợ
    public class SponsorInsert_Req
    {
        [Required(ErrorMessage = "Tên đối tác không được để trống")]
        [StringLength(200, ErrorMessage = "Tên đối tác tối đa 200 ký tự")]
        public string SponsorName { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Bạn chưa chọn vị trí")]
        public int DisplayOrder { get; set; }

        public string? LogoUrl { get; set; }
    }

    public class SponsorUpdate_Req
    {
        [Range(1, int.MaxValue, ErrorMessage = "Đối tác không tồn tại")]
        public int SponsorID { get; set; }

        [Required(ErrorMessage = "Tên đối tác không được để trống")]
        [StringLength(200, ErrorMessage = "Tên đối tác tối đa 200 ký tự")]
        public string SponsorName { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Bạn chưa chọn vị trí")]
        public int DisplayOrder { get; set; }

        public string? LogoUrl { get; set; }
    }
    #endregion

    #region Quản lý đối tác tiêu biểu
    /// <summary>
    /// Dữ liệu form Thêm đối tác tiêu biểu gửi từ trình duyệt lên CMS
    /// </summary>
    public class SitePartnerInsert_Req
    {
        /// <summary>
        /// Tên đối tác, bắt buộc, tối đa 200 ký tự
        /// </summary>
        [Required(ErrorMessage = "Tên đối tác không được để trống")]
        [StringLength(200, ErrorMessage = "Tên đối tác tối đa 200 ký tự")]
        public string PartnerName { get; set; } = string.Empty;

        /// <summary>
        /// Vị trí hiển thị chọn ở dropdown (1-100)
        /// </summary>
        [Range(1, 100, ErrorMessage = "Bạn chưa chọn vị trí")]
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Đường dẫn logo vừa upload, bắt buộc
        /// </summary>
        [Required(ErrorMessage = "Logo đối tác không được để trống")]
        public string LogoUrl { get; set; } = string.Empty;
    }

    /// <summary>
    /// Dữ liệu form Sửa đối tác tiêu biểu gửi từ trình duyệt lên CMS
    /// </summary>
    public class SitePartnerUpdate_Req
    {
        /// <summary>
        /// Mã đối tác đang sửa
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Đối tác không tồn tại")]
        public int PartnerID { get; set; }

        /// <summary>
        /// Tên đối tác, bắt buộc, tối đa 200 ký tự
        /// </summary>
        [Required(ErrorMessage = "Tên đối tác không được để trống")]
        [StringLength(200, ErrorMessage = "Tên đối tác tối đa 200 ký tự")]
        public string PartnerName { get; set; } = string.Empty;

        /// <summary>
        /// Vị trí hiển thị chọn ở dropdown (1-100)
        /// </summary>
        [Range(1, 100, ErrorMessage = "Bạn chưa chọn vị trí")]
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Đường dẫn logo hiện tại hoặc logo mới upload, bắt buộc
        /// </summary>
        [Required(ErrorMessage = "Logo đối tác không được để trống")]
        public string LogoUrl { get; set; } = string.Empty;
    }
    #endregion

    #region Quản lý năng lực và chứng chỉ
    /// <summary>
    /// Dữ liệu form Thêm năng lực, chứng chỉ gửi từ trình duyệt lên CMS
    /// </summary>
    public class CapabilityInsert_Req
    {
        /// <summary>
        /// Vị trí hiển thị chọn ở dropdown (1-10)
        /// </summary>
        [Range(1, 10, ErrorMessage = "Bạn chưa chọn vị trí")]
        public int Position { get; set; }

        /// <summary>
        /// Tiêu đề năng lực, bắt buộc, tối đa 200 ký tự
        /// </summary>
        [Required(ErrorMessage = "Tiêu đề không được để trống")]
        [StringLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự")]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Nội dung mô tả, tối đa 2000 ký tự
        /// </summary>
        [StringLength(2000, ErrorMessage = "Nội dung tối đa 2000 ký tự")]
        public string? Description { get; set; }

        /// <summary>
        /// Link khi bấm vào khối năng lực, tối đa 500 ký tự
        /// </summary>
        [StringLength(500, ErrorMessage = "Link CTA tối đa 500 ký tự")]
        public string? LinkCta { get; set; }

        /// <summary>
        /// Đường dẫn ảnh đại diện vừa upload, để trống nếu không có
        /// </summary>
        public string? Icon { get; set; }
    }

    /// <summary>
    /// Dữ liệu form Sửa năng lực, chứng chỉ gửi từ trình duyệt lên CMS
    /// </summary>
    public class CapabilityUpdate_Req
    {
        /// <summary>
        /// Mã năng lực đang sửa
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "Năng lực không tồn tại")]
        public int CapabilityID { get; set; }

        /// <summary>
        /// Vị trí hiển thị chọn ở dropdown (1-10)
        /// </summary>
        [Range(1, 10, ErrorMessage = "Bạn chưa chọn vị trí")]
        public int Position { get; set; }

        /// <summary>
        /// Tiêu đề năng lực, bắt buộc, tối đa 200 ký tự
        /// </summary>
        [Required(ErrorMessage = "Tiêu đề không được để trống")]
        [StringLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự")]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Nội dung mô tả, tối đa 2000 ký tự; để trống để xóa trắng
        /// </summary>
        [StringLength(2000, ErrorMessage = "Nội dung tối đa 2000 ký tự")]
        public string? Description { get; set; }

        /// <summary>
        /// Link khi bấm vào khối năng lực, tối đa 500 ký tự; để trống để xóa link
        /// </summary>
        [StringLength(500, ErrorMessage = "Link CTA tối đa 500 ký tự")]
        public string? LinkCta { get; set; }

        /// <summary>
        /// Đường dẫn ảnh hiện tại hoặc ảnh mới upload, để trống nếu không có
        /// </summary>
        public string? Icon { get; set; }
    }
    #endregion

    #region Thông tin liên hệ
    public class ContactManageSection_ViewModel
    {
        public int ContactID { get; set; }
        public string ContactType { get; set; } = string.Empty;
        public string ContactTypeLabel { get; set; } = string.Empty;
        public string SectionTitle { get; set; } = string.Empty;
        public string Representative { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Fax { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
    }

    public class ContactManageInfo_ViewModel
    {
        public string ContactType { get; set; } = string.Empty;
        public string ContactTypeLabel { get; set; } = string.Empty;
        public string SectionTitle { get; set; } = string.Empty;
        public string Representative { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Fax { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
    }

    public class ContactUpdate_Req
    {
        [Required(ErrorMessage = "Loại liên hệ không được để trống")]
        public string ContactType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Người đại diện không được để trống")]
        public string Representative { get; set; } = string.Empty;

        [Required(ErrorMessage = "Số điện thoại không được để trống")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Fax không được để trống")]
        public string Fax { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Địa chỉ không được để trống")]
        public string Address { get; set; } = string.Empty;
    }
    #endregion
}
