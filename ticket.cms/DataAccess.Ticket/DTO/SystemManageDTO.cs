using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DTO
{

    #region Sơ đồ rạp
    public class HallManage
    {
        public int HallId { get; set; }
        public string HallName { get; set; }
        public int VenueId { get; set; }
        public string? VenueName { get; set; }
        public int Capacity { get; set; }
        public string? Scale { get; set; }
        public string? BackgroundImageUrl { get; set; }
        public string Note { get; set; }
        public string DisplayStatus { get; set; }   // UNUSED | IN_USE | CLOSED
        public string? DisplayStatusText { get; set; }
        public string StoredStatus { get; set; }    // UNUSED | IN_USE | CLOSED
        public int SeatTypeCount { get; set; }
        public int TotalSeats { get; set; }
        public string AllowedActions { get; set; }  // VIEW,EDIT,DELETE...
        public DateTime CreatedDate { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }
    }

    public class HallManageDetail
    {
        public int HallId { get; set; }
        public string HallName { get; set; }
        public int VenueId { get; set; }
        public string? VenueName { get; set; }
        public string? VenueAddr { get; set; }
        public int Capacity { get; set; }
        public string? Scale { get; set; }
        public string? BackgroundImageUrl { get; set; }
        public string Note { get; set; }
        public string StoredStatus { get; set; }
        public string DisplayStatus { get; set; }   // UNUSED | IN_USE | CLOSED
        public string? DisplayStatusText { get; set; }
        public int TotalSeats { get; set; }
        public int SeatTypeCount { get; set; }
        public int ActiveSchedules { get; set; }
        public int TotalLifetimeSchedules { get; set; }
        public string? AllowedActions { get; set; }

        // JSON từ SP (có thể deserialize)
        public string SeatTypeConfigJson { get; set; }
        public string SeatTypeCountJson { get; set; }

        // Optional: parse JSON thành object
        public string SeatTypeConfigs { get; set; }
        public string SeatMapJson { get; set; }
    }

    /// <summary>
    /// Dữ liệu lưu thông tin rạp và cấu hình loại ghế; danh sách ghế được lưu ở bước riêng.
    /// </summary>
    public class HallSaveWizard_DbReq
    {
        public string? SaveKey { get; set; }
        public string? CoordinatesJson { get; set; }
        public string? BackgroundHash { get; set; }
        public string? SeatsJson { get; set; }
        public int HallId { get; set; }
        public int VenueId { get; set; }
        public string HallName { get; set; }
        public int Capacity { get; set; }
        public string? Scale { get; set; }
        public string? BackgroundImageUrl { get; set; }
        public string? Note { get; set; }
        public string Status { get; set; }
        public string SeatTypesJson { get; set; }
        public string UpdatedBy { get; set; }
    }

    public class HallManageInsert_DbReq
    {
        public int VenueId { get; set; }
        public string HallName { get; set; }
        public string Note { get; set; }
        public string SeatTypesJson { get; set; }
        public string CreatedBy { get; set; }
    }

    public class HallImportSeatMap_DbReq
    {
        public int HallId { get; set; }
        public int? TempHallId { get; set; } = 0;
        public string SeatsJson { get; set; }
        public string Mode { get; set; } = "SAVE";
        public string UpdatedBy { get; set; }
    }

    public class HallManageUpdate_DbReq
    {
        public int HallId { get; set; }
        public string HallName { get; set; }
        public string Note { get; set; }
        public string SeatTypesJson { get; set; }
        public string UpdatedBy { get; set; }
    }

    public class HallUpdateSeatCoordinates_DbReq
    {
        public int HallId { get; set; }
        public string CoordinatesJson { get; set; }
        public string UpdatedBy { get; set; }
    }

    public class HallManageChangeStatus_DbReq
    {
        public int HallId { get; set; }
        public string Action { get; set; } // "CLOSE" | "OPEN"
        public string UpdatedBy { get; set; }
    }

    public class HallManageDelete_DbReq
    {
        public int HallId { get; set; }
        public string DeletedBy { get; set; }
    }

    public class SeatMapView
    {
        public int HallSeatTypeId { get; set; }
        public int SeatId { get; set; }

        // Tên ghế (VD: A1, B10)
        public string SeatName { get; set; }

        // Tên hàng (VD: A, B, C)
        public string RowName { get; set; }

        // Số thứ tự ghế trong hàng
        public int SeatNumber { get; set; }

        // Loại ghế (VD: VIP, Thường, Đôi)
        public string SeatType { get; set; }

        // Mã màu hex hiển thị trên sơ đồ
        public string Color { get; set; }

        // Giá mặc định của loại ghế
        public long DefaultPrice { get; set; }

        // Class CSS để định dạng giao diện (nếu có)
        public string HtmlCssClass { get; set; }

        // Tọa độ lưới (Grid System)
        public int? GridRow { get; set; }
        public int? GridColumn { get; set; }

        // Tọa độ tuyệt đối (Pixel/Percent)
        public decimal? Pos_X { get; set; }
        public decimal? Pos_Y { get; set; }

        // Kích thước hiển thị của ghế
        public decimal? Width { get; set; }
        public decimal? Height { get; set; }
    }

    public class HallSeatType
    {
        public int HallSeatTypeId { get; set; }
        public int HallId { get; set; }
        public string SeatTypeName { get; set; }
        public long DefaultPrice { get; set; } // SQL là Money/Decimal
        public string Color { get; set; }
        public int SortOrder { get; set; }
        public int? ItemID { get; set; } // Để Nullable vì thường ID ngoại lai có thể null
    }
    #endregion

    #region Quản lý tin tức
    public class NewsManage
    {
        // --- 1. THUỘC TÍNH TỪ RS1 (NewsCategories) ---
        public int CategoryID { get; set; }
        public string CategoryName { get; set; }
        public string CategoryStatus { get; set; }
        public int ArticleCount { get; set; } // Số bài viết trong chuyên mục
        public bool IsProtect { get; set; } 

        // --- 2. THUỘC TÍNH TỪ RS2 (NewsArticles) ---
        public int ArticleID { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string ThumbnailUrl { get; set; }
        public DateTime? PublishedAt { get; set; }
        public string Status { get; set; } // Trạng thái bài viết
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // --- 3. THUỘC TÍNH BỔ TRỢ (Dùng để xử lý Tree Table) ---

        /// <summary>
        /// Xác định dòng này là Chuyên mục (Cha) hay Bài viết (Con)
        /// </summary>
        public bool IsParent { get; set; }

        /// <summary>
        /// ID của cha (Dùng để TableRenderer.js ẩn/hiện)
        /// Nếu là cha thì ParentID = 0
        /// </summary>
        public int ParentID { get; set; }

        /// <summary>
        /// Khóa duy nhất kết hợp tiền tố để tránh trùng ID giữa Cat và Art
        /// Ví dụ: "CAT_10" hoặc "ART_205"
        /// </summary>
        public string UniqueKey { get; set; }

        /// <summary>
        /// Level phân cấp (0: Cha, 1: Con) dùng để tính toán Padding CSS
        /// </summary>
        public int Level { get; set; }
        public string Slug { get; set; }
        public string SeoTitle { get; set; }
    }

    /// <summary>
    /// DTO cho SP CMS_SP_NewsArticle_GetList — danh sách bài viết phẳng
    /// </summary>
    public class NewsArticleListItem
    {
        public int ArticleID { get; set; }
        public int? CategoryID { get; set; }
        public string CategoryName { get; set; }
        public string Title { get; set; }
        public string? SubTag { get; set; }
        public string Description { get; set; }
        public string ThumbnailUrl { get; set; }
        public DateTime? PublishedAt { get; set; }
        public int ViewCount { get; set; }
        public string Status { get; set; }
        public string StatusCode { get; set; }
        public string StatusName { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
        public string Slug { get; set; }
        public int TotalRecords { get; set; }
    }

    public class NewsCategory
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? Slug { get; set; }
        public string? SubTags { get; set; }
        public string Status { get; set; } = string.Empty;
        public string StatusCode { get; set; } = string.Empty;
        public string StatusName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public string? UpdatedBy { get; set; }
        public int ArticleCount { get; set; }
        public bool IsProtect { get; set; }
        public int TotalRecords { get; set; }
    }

    public class NewsCategoryDetail
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? Slug { get; set; }
        public string? SubTags { get; set; }
        public string Status { get; set; } = string.Empty;
        public string StatusCode { get; set; } = string.Empty;
        public string StatusName { get; set; } = string.Empty;
        public bool IsProtect { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
    }

    public class NewsCategoryInsert_DbReq
    {
        public string CategoryName { get; set; } = string.Empty;
        public string? Slug { get; set; }
        public string? SubTags { get; set; }
        public string? Status { get; set; }
        public string? CreatedBy { get; set; }
    }

    public class NewsCategoryUpdate_DbReq
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? Slug { get; set; }
        public string? SubTags { get; set; }
        public string? Status { get; set; }
        public string? UpdatedBy { get; set; }
    }

    public class NewsCategoryToggleStatus_DbReq
    {
        public int CategoryID { get; set; }
        public string? UpdatedBy { get; set; }
    }

    public class NewsCategoryDelete_DbReq
    {
        public int CategoryID { get; set; }
        public string? DeletedBy { get; set; }
    }

    public class NewsArticle
    {
        public int ArticleID { get; set; }
        public int? CategoryID { get; set; }
        public string CategoryName { get; set; }
        public string Title { get; set; }
        public string? SubTag { get; set; }
        public string Description { get; set; }
        public string ThumbnailUrl { get; set; }
        public string ContentHTML { get; set; }
        public DateTime? PublishedAt { get; set; }
        public int ViewCount { get; set; }
        public string Status { get; set; }
        public string StatusCode { get; set; }
        public string StatusName { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
        public string Slug { get; set; }
        public string SeoTitle { get; set; }
        public string SeoDescription { get; set; }
        public string SeoKeyword { get; set; }
        public string SeoImage { get; set; }
    }

    public class NewsArticleInsert_DbReq
    {
        public string Title { get; set; }
        public string? SubTag { get; set; }
        public string? Description { get; set; }
        public int? CategoryID { get; set; }
        public string? ThumbnailUrl { get; set; }
        public string? ContentHTML { get; set; }
        public DateTime? PublishedAt { get; set; }
        public string? Status { get; set; }
        public string? CreatedBy { get; set; }
        public string? Slug { get; set; }
        public string? SeoTitle { get; set; }
        public string? SeoDescription { get; set; }
        public string? SeoKeyword { get; set; }
        public string? SeoImage { get; set; }
    }

    public class NewsArticleUpdate_DbReq
    {
        public int ArticleID { get; set; }
        public string? Title { get; set; }
        public string? SubTag { get; set; }
        public string? Description { get; set; }
        public int? CategoryID { get; set; }
        public string? ThumbnailUrl { get; set; }
        public string? ContentHTML { get; set; }
        public DateTime? PublishedAt { get; set; }
        public string? Status { get; set; }
        public string? Slug { get; set; }
        public string? SeoTitle { get; set; }
        public string? SeoDescription { get; set; }
        public string? SeoKeyword { get; set; }
        public string? SeoImage { get; set; }
        public string? UpdatedBy { get; set; }
    }
    #endregion

}
