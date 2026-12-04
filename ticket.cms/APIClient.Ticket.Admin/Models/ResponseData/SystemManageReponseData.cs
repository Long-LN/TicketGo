using System;
using System.Collections.Generic;
using System.Text;

namespace APIClient.Ticket.Admin.Models.ResponseData
{
    public partial class ClientResponse
    {
        public partial class TicketAPIsAdmin
        {

            #region Sơ đồ rạp
            public class HallManageGetList
            {
                public int TotalRecords { get; set; }
                public List<HallManageDto> HallManages { get; set; } = new List<HallManageDto>();
            }

            public class HallManageGetByID
            {
                public HallManageDetailDto HallManageDetail { get; set; }
            }

            public class HallManageInsert
            {
                public int NewHallID { get; set; }
            }

            public class HallGetSeatMap
            {
                public List<SeatMapViewDto> SeatMapViews { get; set; } = new List<SeatMapViewDto>();
            }

            public class HallSeatTypeGetByHall
            {
                public List<HallSeatTypeDto> HallSeatTypes { get; set; } = new List<HallSeatTypeDto>();
            }

            public class HallManageDto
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

            public class HallManageDetailDto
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

                public string SeatTypeConfigJson { get; set; }
                public string SeatTypeCountJson { get; set; }

                public string SeatTypeConfigs { get; set; }
                public string SeatMapJson { get; set; }
            }

            public class SeatMapViewDto
            {
                public int HallSeatTypeId { get; set; }
                public int SeatId { get; set; }

                public string SeatName { get; set; }

                public string RowName { get; set; }

                public int SeatNumber { get; set; }

                public string SeatType { get; set; }

                public string Color { get; set; }

                public long DefaultPrice { get; set; }

                public string HtmlCssClass { get; set; }

                public int? GridRow { get; set; }
                public int? GridColumn { get; set; }

                public decimal? Pos_X { get; set; }
                public decimal? Pos_Y { get; set; }

                public decimal? Width { get; set; }
                public decimal? Height { get; set; }
            }

            public class HallSeatTypeDto
            {
                public int HallSeatTypeId { get; set; }
                public int HallId { get; set; }
                public string SeatTypeName { get; set; }
                public long DefaultPrice { get; set; }
                public string Color { get; set; }
                public int SortOrder { get; set; }
                public int? ItemID { get; set; }
            }
            #endregion

            #region Quản lý tin tức
            public class NewsGetTree
            {
                public int TotalRecords { get; set; }
                public List<NewsManageDto> NewsManages { get; set; } = new List<NewsManageDto>();
            }

            public class NewsArticleGetList
            {
                public int TotalRecords { get; set; }
                public List<NewsArticleListItemDto> NewsArticles { get; set; } = new List<NewsArticleListItemDto>();
            }

            public class NewsArticleListItemDto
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

            public class NewsCategoryGetList
            {
                public int TotalRecords { get; set; }
                public List<NewsCategoryDto> NewsCategories { get; set; } = new List<NewsCategoryDto>();
            }

            public class NewsCategoryGetById
            {
                public int TotalRecords { get; set; }
                public NewsCategoryDetailDto? NewsCategory { get; set; }
            }

            public class NewsCategoryInsert
            {
                public int NewCategoryID { get; set; }
            }

            public class NewsArticleGetById
            {
                public NewsArticleDto? NewsArticle { get; set; }
            }

            public class NewsArticleInsert
            {
                public int NewArticleID { get; set; }
            }

            public class NewsManageDto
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

            public class NewsCategoryDto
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

            public class NewsCategoryDetailDto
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

            public class NewsArticleDto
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
            #endregion


            #region Quản lý banner
            public class BannerGetList
            {
                public int TotalRecords { get; set; }
                public List<BannerGeneralInfo> Banners { get; set; } = new();
            }

            public class BannerGetDetail
            {
                public BannerInfo? BannerInfo { get; set; }
            }

            public class BannerInsert
            {
                public int NewBannerID { get; set; }
            }

            public class BannerGeneralInfo
            {
                public int BannerID { get; set; }
                public int CategoryID { get; set; }
                public string CategoryCode { get; set; } = string.Empty;
                public string BannerName { get; set; } = string.Empty;

                public string? Title { get; set; }
                public string BannerType { get; set; } = string.Empty;
                public int Position { get; set; }
                public string ImageUrl { get; set; } = string.Empty;
                public string? VideoUrl { get; set; }
                public string? RedirectUrl { get; set; }

                public string? ButtonUrl { get; set; }
                public string? Slogan { get; set; }
                public string? Description { get; set; }
                public string? ButtonText { get; set; }
                public string? BannerShape { get; set; }
                public string? PatternImageUrl { get; set; }
                public string Status { get; set; } = string.Empty;
                public DateTime CreatedAt { get; set; }
                public string? CreatedBy { get; set; }
                public DateTime? UpdatedAt { get; set; }
                public string? UpdatedBy { get; set; }
            }

            public class BannerInfo
            {
                public int BannerID { get; set; }
                public int CategoryID { get; set; }
                public string CategoryCode { get; set; } = string.Empty;
                public string BannerName { get; set; } = string.Empty;

                public string? Title { get; set; }
                public string BannerType { get; set; } = string.Empty;
                public int Position { get; set; }
                public string ImageUrl { get; set; } = string.Empty;
                public string? VideoUrl { get; set; }
                public string? RedirectUrl { get; set; }

                public string? ButtonUrl { get; set; }
                public string? Slogan { get; set; }
                public string? Description { get; set; }
                public string? ButtonText { get; set; }
                public string? BannerShape { get; set; }
                public string? PatternImageUrl { get; set; }
                public string Status { get; set; } = string.Empty;
                public DateTime CreatedAt { get; set; }
                public string? CreatedBy { get; set; }
                public DateTime? UpdatedAt { get; set; }
                public string? UpdatedBy { get; set; }
            }

            public class BannerCategoryList
            {
                public int TotalRecords { get; set; }
                public List<BannerCategoryInfo> Categories { get; set; } = new();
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

            public class BannerBatchSave
            {
                public int SavedCount { get; set; }
            }
            #endregion

            #region Quản lý bộ máy nhân sự
            public class StaffGetList
            {
                public int TotalRecords { get; set; }
                public List<StaffGeneralInfo> Staffs { get; set; } = new();
            }

            public class StaffGetDetail
            {
                public StaffInfo? StaffInfo { get; set; }
            }

            public class StaffInsert
            {
                public int NewStaffID { get; set; }
            }

            public class StaffGeneralInfo
            {
                public int StaffID { get; set; }
                public string FullName { get; set; } = string.Empty;
                public string Title { get; set; } = string.Empty;
                public int DisplayOrder { get; set; }
                public string? AvatarUrl { get; set; }
                public string? Description { get; set; }
                public string Status { get; set; } = string.Empty;
                public DateTime CreatedAt { get; set; }
                public string CreatedBy { get; set; } = string.Empty;
                public DateTime? UpdatedAt { get; set; }
            }

            public class StaffInfo
            {
                public int StaffID { get; set; }
                public string FullName { get; set; } = string.Empty;
                public string Title { get; set; } = string.Empty;
                public int DisplayOrder { get; set; }
                public string? AvatarUrl { get; set; }
                public string? Description { get; set; }
                public string Status { get; set; } = string.Empty;
                public DateTime CreatedAt { get; set; }
                public string CreatedBy { get; set; } = string.Empty;
                public DateTime? UpdatedAt { get; set; }
            }
            #endregion

            #region Quản lý đối tác tài trợ
            public class SponsorGetList
            {
                public int TotalRecords { get; set; }
                public List<SponsorGeneralInfo> Sponsors { get; set; } = new();
            }

            public class SponsorGetDetail
            {
                public SponsorInfo? SponsorInfo { get; set; }
            }

            public class SponsorInsert
            {
                public int NewSponsorID { get; set; }
            }

            public class SponsorGeneralInfo
            {
                public int SponsorID { get; set; }
                public string SponsorName { get; set; } = string.Empty;
                public string? LogoUrl { get; set; }
                public int DisplayOrder { get; set; }
                public string Status { get; set; } = string.Empty;
                public DateTime CreatedAt { get; set; }
                public string CreatedBy { get; set; } = string.Empty;
                public DateTime? UpdatedAt { get; set; }
            }

            public class SponsorInfo
            {
                public int SponsorID { get; set; }
                public string SponsorName { get; set; } = string.Empty;
                public string? LogoUrl { get; set; }
                public int DisplayOrder { get; set; }
                public string Status { get; set; } = string.Empty;
                public DateTime CreatedAt { get; set; }
                public string CreatedBy { get; set; } = string.Empty;
                public DateTime? UpdatedAt { get; set; }
            }
            #endregion

            #region Quản lý đối tác tiêu biểu
            /// <summary>
            /// Danh sách đối tác nhận về từ APIs.Admin
            /// </summary>
            public class SitePartnerGetList
            {
                /// <summary>
                /// Tổng số bản ghi khớp điều kiện (không tính phân trang)
                /// </summary>
                public int TotalRecords { get; set; }
                /// <summary>
                /// Danh sách đối tác của trang đang lấy
                /// </summary>
                public List<SitePartnerGeneralInfo> SitePartners { get; set; } = new();
            }

            /// <summary>
            /// Chi tiết một đối tác nhận về từ APIs.Admin
            /// </summary>
            public class SitePartnerGetDetail
            {
                /// <summary>
                /// Thông tin đối tác, rỗng nếu không tìm thấy hoặc đã bị xóa
                /// </summary>
                public SitePartnerInfo? SitePartnerInfo { get; set; }
            }

            /// <summary>
            /// Kết quả thêm đối tác, chứa mã vừa tạo
            /// </summary>
            public class SitePartnerInsert
            {
                /// <summary>
                /// Mã của đối tác vừa tạo
                /// </summary>
                public int NewPartnerID { get; set; }
            }

            /// <summary>
            /// Một dòng đối tác hiển thị trên bảng CMS
            /// </summary>
            public class SitePartnerGeneralInfo
            {
                /// <summary>
                /// Mã đối tác
                /// </summary>
                public int PartnerID { get; set; }
                /// <summary>
                /// Tên đối tác
                /// </summary>
                public string PartnerName { get; set; } = string.Empty;
                /// <summary>
                /// Đường dẫn đầy đủ của logo
                /// </summary>
                public string? LogoUrl { get; set; }
                /// <summary>
                /// Website của đối tác
                /// </summary>
                public string? WebsiteUrl { get; set; }
                /// <summary>
                /// Vị trí hiển thị trên trang chủ (1-100, không trùng)
                /// </summary>
                public int DisplayOrder { get; set; }
                /// <summary>
                /// Trạng thái hiển thị của bản ghi
                /// </summary>
                public string Status { get; set; } = string.Empty;
                /// <summary>
                /// Thời điểm tạo
                /// </summary>
                public DateTime CreatedAt { get; set; }
                /// <summary>
                /// Tài khoản đã tạo
                /// </summary>
                public string? CreatedBy { get; set; }
                /// <summary>
                /// Thời điểm sửa gần nhất
                /// </summary>
                public DateTime? UpdatedAt { get; set; }
                /// <summary>
                /// Tài khoản sửa gần nhất
                /// </summary>
                public string? UpdatedBy { get; set; }
            }

            /// <summary>
            /// Thông tin đối tác dùng để điền form Sửa
            /// </summary>
            public class SitePartnerInfo
            {
                /// <summary>
                /// Mã đối tác
                /// </summary>
                public int PartnerID { get; set; }
                /// <summary>
                /// Tên đối tác
                /// </summary>
                public string PartnerName { get; set; } = string.Empty;
                /// <summary>
                /// Đường dẫn đầy đủ của logo
                /// </summary>
                public string? LogoUrl { get; set; }
                /// <summary>
                /// Website của đối tác
                /// </summary>
                public string? WebsiteUrl { get; set; }
                /// <summary>
                /// Vị trí hiển thị trên trang chủ (1-100, không trùng)
                /// </summary>
                public int DisplayOrder { get; set; }
                /// <summary>
                /// Trạng thái hiển thị của bản ghi
                /// </summary>
                public string Status { get; set; } = string.Empty;
                /// <summary>
                /// Thời điểm tạo
                /// </summary>
                public DateTime CreatedAt { get; set; }
                /// <summary>
                /// Tài khoản đã tạo
                /// </summary>
                public string? CreatedBy { get; set; }
                /// <summary>
                /// Thời điểm sửa gần nhất
                /// </summary>
                public DateTime? UpdatedAt { get; set; }
                /// <summary>
                /// Tài khoản sửa gần nhất
                /// </summary>
                public string? UpdatedBy { get; set; }
            }
            #endregion

            #region Quản lý năng lực và chứng chỉ
            /// <summary>
            /// Danh sách năng lực nhận về từ APIs.Admin
            /// </summary>
            public class CapabilityGetList
            {
                /// <summary>
                /// Tổng số bản ghi khớp điều kiện (không tính phân trang)
                /// </summary>
                public int TotalRecords { get; set; }
                /// <summary>
                /// Danh sách năng lực của trang đang lấy
                /// </summary>
                public List<CapabilityGeneralInfo> Capabilities { get; set; } = new();
            }

            /// <summary>
            /// Chi tiết một năng lực nhận về từ APIs.Admin
            /// </summary>
            public class CapabilityGetDetail
            {
                /// <summary>
                /// Thông tin năng lực, rỗng nếu không tìm thấy hoặc đã bị xóa
                /// </summary>
                public CapabilityInfo? CapabilityInfo { get; set; }
            }

            /// <summary>
            /// Kết quả thêm năng lực, chứa mã vừa tạo
            /// </summary>
            public class CapabilityInsert
            {
                /// <summary>
                /// Mã của năng lực vừa tạo
                /// </summary>
                public int NewCapabilityID { get; set; }
            }

            /// <summary>
            /// Một dòng năng lực hiển thị trên bảng CMS
            /// </summary>
            public class CapabilityGeneralInfo
            {
                /// <summary>
                /// Mã năng lực
                /// </summary>
                public int CapabilityID { get; set; }
                /// <summary>
                /// Vị trí hiển thị trên trang chủ (1-10, không trùng)
                /// </summary>
                public int? Position { get; set; }
                /// <summary>
                /// Đường dẫn đầy đủ của ảnh đại diện, rỗng nếu chưa có ảnh
                /// </summary>
                public string? Icon { get; set; }
                /// <summary>
                /// Tiêu đề năng lực
                /// </summary>
                public string Title { get; set; } = string.Empty;
                /// <summary>
                /// Nội dung mô tả
                /// </summary>
                public string? Description { get; set; }
                /// <summary>
                /// Link khi bấm vào khối năng lực
                /// </summary>
                public string? LinkCta { get; set; }
                /// <summary>
                /// Trạng thái hiển thị của bản ghi
                /// </summary>
                public string Status { get; set; } = string.Empty;
                /// <summary>
                /// Thời điểm tạo
                /// </summary>
                public DateTime CreatedDate { get; set; }
                /// <summary>
                /// Tài khoản đã tạo
                /// </summary>
                public string CreatedBy { get; set; } = string.Empty;
                /// <summary>
                /// Thời điểm sửa gần nhất
                /// </summary>
                public DateTime? UpdatedDate { get; set; }
                /// <summary>
                /// Tài khoản sửa gần nhất
                /// </summary>
                public string? UpdatedBy { get; set; }
            }

            /// <summary>
            /// Thông tin năng lực dùng để điền form Sửa
            /// </summary>
            public class CapabilityInfo
            {
                /// <summary>
                /// Mã năng lực
                /// </summary>
                public int CapabilityID { get; set; }
                /// <summary>
                /// Vị trí hiển thị trên trang chủ (1-10, không trùng)
                /// </summary>
                public int? Position { get; set; }
                /// <summary>
                /// Đường dẫn đầy đủ của ảnh đại diện, rỗng nếu chưa có ảnh
                /// </summary>
                public string? Icon { get; set; }
                /// <summary>
                /// Tiêu đề năng lực
                /// </summary>
                public string Title { get; set; } = string.Empty;
                /// <summary>
                /// Nội dung mô tả
                /// </summary>
                public string? Description { get; set; }
                /// <summary>
                /// Link khi bấm vào khối năng lực
                /// </summary>
                public string? LinkCta { get; set; }
                /// <summary>
                /// Trạng thái hiển thị của bản ghi
                /// </summary>
                public string Status { get; set; } = string.Empty;
                /// <summary>
                /// Thời điểm tạo
                /// </summary>
                public DateTime CreatedDate { get; set; }
                /// <summary>
                /// Tài khoản đã tạo
                /// </summary>
                public string CreatedBy { get; set; } = string.Empty;
                /// <summary>
                /// Thời điểm sửa gần nhất
                /// </summary>
                public DateTime? UpdatedDate { get; set; }
                /// <summary>
                /// Tài khoản sửa gần nhất
                /// </summary>
                public string? UpdatedBy { get; set; }
            }
            #endregion

            #region Thông tin liên hệ
            public class ContactGetAll
            {
                public int TotalRecords { get; set; }
                public List<ContactInfo> Contacts { get; set; } = new();
            }

            public class ContactInfo
            {
                public int ContactID { get; set; }
                public string ContactType { get; set; } = string.Empty;
                public string Representative { get; set; } = string.Empty;
                public string Phone { get; set; } = string.Empty;
                public string Fax { get; set; } = string.Empty;
                public string Email { get; set; } = string.Empty;
                public string Address { get; set; } = string.Empty;
                public string LinkGMap { get; set; } = string.Empty;
                public DateTime? UpdatedAt { get; set; }
                public string UpdatedBy { get; set; } = string.Empty;
            }

            public class ContactSubmissionGetListResponse
            {
                public int TotalRecords { get; set; }
                public int TotalPending { get; set; }
                public int TotalContacted { get; set; }
                public List<ContactSubmissionViewModel> Submissions { get; set; } = new();
            }

            public class ContactSubmissionViewModel
            {
                public int SubmissionId { get; set; }
                public string? FullName { get; set; }
                public string? PhoneNumber { get; set; }
                public string? Email { get; set; }
                public string? FormType { get; set; }
                public string? FormTypeDisplay { get; set; }
                public string? ContentDetail { get; set; }
                public string? Status { get; set; }
                public string? StatusDisplay { get; set; }
                public string? AdminNote { get; set; }
                public string? ContactedAt { get; set; }
                public string? ContactedBy { get; set; }
                public string? InterestedProject { get; set; }
                public string? InterestedCourse { get; set; }
                public string? AppliedPosition { get; set; }
                public string? CvFileUrl { get; set; }
                public string? Message { get; set; }
                public string? CreatedDate { get; set; }
            }
            #endregion
        }
    }
}
