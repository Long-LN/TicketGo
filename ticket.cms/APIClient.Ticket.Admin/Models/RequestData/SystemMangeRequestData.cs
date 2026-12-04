using System;
using System.Collections.Generic;
using System.Text;

namespace APIClient.Ticket.Admin.Models.RequestData
{
    public partial class ClientRequest
    {
        public partial class TicketAPIsAdmin
        {

            #region Sơ đồ rạp
            public class HallManageGetList
            {
                public string? Keyword { get; set; }
                public int VenueId { get; set; } = 0;
                public string? Status { get; set; }
                public DateTime? FromDate { get; set; }
                public DateTime? ToDate { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 20;
            }

            public class HallManageGetByID
            {
                public int HallID { get; set; }
            }

            public class HallManageInsert
            {
                public string? SaveKey { get; set; }
                public string? CoordinatesJson { get; set; }
                public string? BackgroundHash { get; set; }
                public int Capacity { get; set; }
                public string? Scale { get; set; }
                public string? BackgroundImageUrl { get; set; }
                public int VenueId { get; set; }
                public string HallName { get; set; }
                public int TempHallId { get; set; }
                public string? Note { get; set; }
                public string SeatTypesJson { get; set; }
                public string SeatsJson { get; set; } // Danh sách ghế từ file excel
                public string CreatedBy { get; set; }
            }

            public class HallImportSeatMap
            {
                public int HallId { get; set; }
                public int TempHallId { get; set; }
                public string SeatsJson { get; set; }
                public string Mode { get; set; } = "SAVE";
                public string UpdatedBy { get; set; }
            }

            public class HallManageUpdate
            {
                public string? SaveKey { get; set; }
                public string? CoordinatesJson { get; set; }
                public string? BackgroundHash { get; set; }
                public string? SeatMapEditIntentJson { get; set; }
                public int VenueId { get; set; }
                public int Capacity { get; set; }
                public string? Scale { get; set; }
                public string? BackgroundImageUrl { get; set; }
                public int HallId { get; set; }
                public int TempHallId { get; set; }
                public string HallName { get; set; }
                public string? Note { get; set; }
                public string SeatTypesJson { get; set; }
                public string SeatsJson { get; set; } // Danh sách ghế từ file excel
                public string UpdatedBy { get; set; }
            }

            public class HallUpdateSeatCoordinates
            {
                public int HallId { get; set; }
                /// <summary>
                /// JSON: [{"Name":"A28","X":842,"Y":653,"Width":17,"Height":17}, ...]
                /// </summary>
                public string CoordinatesJson { get; set; }
                public string UpdatedBy { get; set; }
            }

            public class HallManageChangeStatus
            {
                public int HallId { get; set; }
                public string Action { get; set; } // "CLOSE" | "OPEN"
                public string UpdatedBy { get; set; }
            }

            public class HallManageDelete
            {
                public int HallId { get; set; }
                public string DeletedBy { get; set; }
            }

            public class HallGetSeatMap
            {
                public int HallID { get; set; }
            }

            public class HallSeatTypeGetByHall
            {
                public int HallID { get; set; }
            }
            #endregion

            #region Quản lý tin tức
            public class NewsGetTree
            {
                public string? Keyword { get; set; }
                public string? Status { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 20;
            }

            public class NewsArticleGetList
            {
                public string? Keyword { get; set; }
                public int? CategoryID { get; set; }
                public string? Status { get; set; }
                public DateTime? FromDate { get; set; }
                public DateTime? ToDate { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 20;
            }

            public class NewsCategoryGetList
            {
                public string? Keyword { get; set; }
                public string? Status { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 50;
            }

            public class NewsCategoryGetById
            {
                public int CategoryID { get; set; }
            }

            public class NewsCategoryInsert
            {
                public string? CategoryName { get; set; }
                public string? Slug { get; set; }
                public string? SubTags { get; set; }
                public string? Status { get; set; }
                public string? CreatedBy { get; set; }
            }

            public class NewsCategoryUpdate
            {
                public int CategoryID { get; set; }
                public string? CategoryName { get; set; }
                public string? Slug { get; set; }
                public string? SubTags { get; set; }
                public string? Status { get; set; }
                public string? UpdatedBy { get; set; }
            }

            public class NewsCategoryToggleStatus
            {
                public int CategoryID { get; set; }
                public string? UpdatedBy { get; set; }
            }

            public class NewsCategoryDelete
            {
                public int CategoryID { get; set; }
                public string? DeletedBy { get; set; }
            }

            public class NewsArticleGetById
            {
                public int ArticleID { get; set; }
            }

            public class NewsArticleInsert
            {
                public string Title { get; set; } = string.Empty;
                public string? SubTag { get; set; }
                public string Description { get; set; } = string.Empty;
                public int CategoryID { get; set; }
                public string ThumbnailUrl { get; set; } = string.Empty;
                public string ContentHTML { get; set; } = string.Empty;
                public DateTime PublishedAt { get; set; }
                public string Status { get; set; } = "ACTIVE";
                public string CreatedBy { get; set; } = string.Empty;
                public string? Slug { get; set; }
                public string? SeoTitle { get; set; }
                public string? SeoDescription { get; set; }
                public string? SeoKeyword { get; set; }
                public string? SeoImage { get; set; }
            }

            public class NewsArticleUpdate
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

            public class NewsArticleToggleStatus
            {
                public int ArticleID { get; set; }
                public string? UpdatedBy { get; set; }
            }

            public class NewsArticleDelete
            {
                public int ArticleID { get; set; }
                public string? DeletedBy { get; set; }
            }
            #endregion


            #region Quản lý banner
            public class BannerGetList
            {
                public string? Keyword { get; set; }
                public string? CategoryCode { get; set; }
                public string? BannerType { get; set; }
                public string? Status { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 20;
            }

            public class BannerGetDetail
            {
                public int BannerID { get; set; }
            }

            public class BannerInsert
            {
                public string CategoryCode { get; set; } = string.Empty;
                public string BannerName { get; set; } = string.Empty;

                public string? Title { get; set; }
                public string BannerType { get; set; } = string.Empty;
                public int Position { get; set; }
                public string? ImageUrl { get; set; }
                public string? VideoUrl { get; set; }
                public string? RedirectUrl { get; set; }

                public string? ButtonUrl { get; set; }
                public string? Slogan { get; set; }
                public string? Description { get; set; }
                public string? ButtonText { get; set; }
                public string? BannerShape { get; set; }
                public string? PatternImageUrl { get; set; }
                public string CreatedBy { get; set; } = string.Empty;
            }

            public class BannerUpdate
            {
                public int BannerID { get; set; }
                public string? BannerName { get; set; }

                public string? Title { get; set; }
                public string? BannerType { get; set; }
                public int? Position { get; set; }
                public string? ImageUrl { get; set; }
                public string? VideoUrl { get; set; }
                public string? RedirectUrl { get; set; }

                public string? ButtonUrl { get; set; }
                public string? Slogan { get; set; }
                public string? Description { get; set; }
                public string? ButtonText { get; set; }
                public string? BannerShape { get; set; }
                public string? PatternImageUrl { get; set; }
                public string UpdatedBy { get; set; } = string.Empty;
            }

            public class BannerDelete
            {
                public int BannerID { get; set; }
                public string DeletedBy { get; set; } = string.Empty;
            }

            public class BannerToggleStatus
            {
                public int BannerID { get; set; }
                public string UpdatedBy { get; set; } = string.Empty;
            }

            public class BannerCategoryList
            {
                public string? Keyword { get; set; }
                public string? Status { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 20;
            }

            public class BannerCategoryAction
            {
                public int CategoryID { get; set; }
                public string UpdatedBy { get; set; } = string.Empty;
            }

            public class BannerBatchItem
            {
                public int BannerID { get; set; }
                public string BannerName { get; set; } = string.Empty;

                public string? Title { get; set; }
                public string BannerType { get; set; } = "IMAGE";
                public string? ImageUrl { get; set; }
                public string? VideoUrl { get; set; }
                public string? RedirectUrl { get; set; }

                public string? ButtonUrl { get; set; }
                public string? Slogan { get; set; }
                public string? Description { get; set; }
                public string? ButtonText { get; set; }
                public string? BannerShape { get; set; }
                public string? PatternImageUrl { get; set; }
            }

            public class BannerBatchSave
            {
                public string CategoryCode { get; set; } = string.Empty;
                public string? CategoryStatus { get; set; }
                public List<BannerBatchItem> Banners { get; set; } = new();
                public string UpdatedBy { get; set; } = string.Empty;
            }
            #endregion

            #region Quản lý bộ máy nhân sự
            public class StaffGetList
            {
                public string? Keyword { get; set; }
                public string? Status { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 50;
            }

            public class StaffGetDetail
            {
                public int StaffID { get; set; }
            }

            public class StaffInsert
            {
                public string FullName { get; set; } = string.Empty;
                public string Title { get; set; } = string.Empty;
                public int DisplayOrder { get; set; }
                public string? AvatarUrl { get; set; }
                public string? Description { get; set; }
                public string CreatedBy { get; set; } = string.Empty;
            }

            public class StaffUpdate
            {
                public int StaffID { get; set; }
                public string? FullName { get; set; }
                public string? Title { get; set; }
                public int DisplayOrder { get; set; }
                public string? AvatarUrl { get; set; }
                public string? Description { get; set; }
                public string UpdatedBy { get; set; } = string.Empty;
            }

            public class StaffDelete
            {
                public int StaffID { get; set; }
                public string DeletedBy { get; set; } = string.Empty;
            }
            #endregion

            #region Quản lý đối tác tài trợ
            public class SponsorGetList
            {
                public string? Status { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 50;
            }

            public class SponsorGetDetail
            {
                public int SponsorID { get; set; }
            }

            public class SponsorInsert
            {
                public string SponsorName { get; set; } = string.Empty;
                public string? LogoUrl { get; set; }
                public int DisplayOrder { get; set; }
                public string CreatedBy { get; set; } = string.Empty;
            }

            public class SponsorUpdate
            {
                public int SponsorID { get; set; }
                public string? SponsorName { get; set; }
                public string? LogoUrl { get; set; }
                public int DisplayOrder { get; set; }
            }

            public class SponsorDelete
            {
                public int SponsorID { get; set; }
            }
            #endregion

            #region Quản lý đối tác tiêu biểu
            /// <summary>
            /// Dữ liệu gửi APIs.Admin để lấy danh sách đối tác tiêu biểu có phân trang
            /// </summary>
            public class SitePartnerGetList
            {
                /// <summary>
                /// Từ khóa tìm kiếm, để trống thì lấy tất cả
                /// </summary>
                public string? Keyword { get; set; }
                /// <summary>
                /// Lọc theo trạng thái, để trống thì lấy tất cả
                /// </summary>
                public string? Status { get; set; }
                /// <summary>
                /// Trang cần lấy, bắt đầu từ 1
                /// </summary>
                public int PageIndex { get; set; } = 1;
                /// <summary>
                /// Số dòng mỗi trang
                /// </summary>
                public int PageSize { get; set; } = 50;
            }

            /// <summary>
            /// Dữ liệu gửi APIs.Admin để xem chi tiết một đối tác
            /// </summary>
            public class SitePartnerGetDetail
            {
                /// <summary>
                /// Mã đối tác
                /// </summary>
                public int PartnerID { get; set; }
            }

            /// <summary>
            /// Dữ liệu gửi APIs.Admin để thêm đối tác mới
            /// </summary>
            public class SitePartnerInsert
            {
                /// <summary>
                /// Tên đối tác
                /// </summary>
                public string PartnerName { get; set; } = string.Empty;
                /// <summary>
                /// Đường dẫn logo đã upload lên S3 (thư mục SitePartner)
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
                /// Tài khoản CMS thực hiện thêm mới
                /// </summary>
                public string CreatedBy { get; set; } = string.Empty;
            }

            /// <summary>
            /// Dữ liệu gửi APIs.Admin để sửa đối tác
            /// </summary>
            public class SitePartnerUpdate
            {
                /// <summary>
                /// Mã đối tác
                /// </summary>
                public int PartnerID { get; set; }
                /// <summary>
                /// Tên đối tác
                /// </summary>
                public string? PartnerName { get; set; }
                /// <summary>
                /// Đường dẫn logo đã upload lên S3 (thư mục SitePartner)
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
                /// Tài khoản CMS thực hiện sửa
                /// </summary>
                public string UpdatedBy { get; set; } = string.Empty;
            }

            /// <summary>
            /// Dữ liệu gửi APIs.Admin để xóa mềm đối tác
            /// </summary>
            public class SitePartnerDelete
            {
                /// <summary>
                /// Mã đối tác
                /// </summary>
                public int PartnerID { get; set; }
                /// <summary>
                /// Tài khoản CMS thực hiện xóa
                /// </summary>
                public string DeletedBy { get; set; } = string.Empty;
            }
            #endregion

            #region Quản lý năng lực và chứng chỉ
            /// <summary>
            /// Dữ liệu gửi APIs.Admin để lấy danh sách năng lực có phân trang
            /// </summary>
            public class CapabilityGetList
            {
                /// <summary>
                /// Từ khóa tìm kiếm, để trống thì lấy tất cả
                /// </summary>
                public string? Keyword { get; set; }
                /// <summary>
                /// Lọc theo trạng thái, để trống thì lấy tất cả
                /// </summary>
                public string? Status { get; set; }
                /// <summary>
                /// Trang cần lấy, bắt đầu từ 1
                /// </summary>
                public int PageIndex { get; set; } = 1;
                /// <summary>
                /// Số dòng mỗi trang
                /// </summary>
                public int PageSize { get; set; } = 50;
            }

            /// <summary>
            /// Dữ liệu gửi APIs.Admin để xem chi tiết một năng lực
            /// </summary>
            public class CapabilityGetDetail
            {
                /// <summary>
                /// Mã năng lực
                /// </summary>
                public int CapabilityID { get; set; }
            }

            /// <summary>
            /// Dữ liệu gửi APIs.Admin để thêm năng lực mới
            /// </summary>
            public class CapabilityInsert
            {
                /// <summary>
                /// Vị trí hiển thị trên trang chủ (1-10, không trùng)
                /// </summary>
                public int Position { get; set; }
                /// <summary>
                /// Đường dẫn ảnh đại diện đã upload lên S3 (thư mục Capability), để trống nếu không có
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
                /// Link khi bấm vào khối năng lực (https:// hoặc đường dẫn bắt đầu bằng /)
                /// </summary>
                public string? LinkCta { get; set; }
                /// <summary>
                /// Tài khoản CMS thực hiện thêm mới
                /// </summary>
                public string CreatedBy { get; set; } = string.Empty;
            }

            /// <summary>
            /// Dữ liệu gửi APIs.Admin để sửa năng lực
            /// </summary>
            public class CapabilityUpdate
            {
                /// <summary>
                /// Mã năng lực
                /// </summary>
                public int CapabilityID { get; set; }
                /// <summary>
                /// Vị trí hiển thị trên trang chủ (1-10, không trùng)
                /// </summary>
                public int Position { get; set; }
                /// <summary>
                /// Đường dẫn ảnh đại diện đã upload lên S3 (thư mục Capability), để trống nếu không có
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
                /// Link khi bấm vào khối năng lực (https:// hoặc đường dẫn bắt đầu bằng /)
                /// </summary>
                public string? LinkCta { get; set; }
                /// <summary>
                /// Tài khoản CMS thực hiện sửa
                /// </summary>
                public string UpdatedBy { get; set; } = string.Empty;
            }

            /// <summary>
            /// Dữ liệu gửi APIs.Admin để xóa mềm năng lực
            /// </summary>
            public class CapabilityDelete
            {
                /// <summary>
                /// Mã năng lực
                /// </summary>
                public int CapabilityID { get; set; }
                /// <summary>
                /// Tài khoản CMS thực hiện xóa
                /// </summary>
                public string DeletedBy { get; set; } = string.Empty;
            }
            #endregion

            #region Thông tin liên hệ
            public class ContactGetAll
            {
            }

            public class ContactUpdate
            {
                public string ContactType { get; set; } = string.Empty;
                public string Representative { get; set; } = string.Empty;
                public string Phone { get; set; } = string.Empty;
                public string Fax { get; set; } = string.Empty;
                public string Email { get; set; } = string.Empty;
                public string Address { get; set; } = string.Empty;
                public string LinkGMap { get; set; } = string.Empty;
                public string UpdatedBy { get; set; } = string.Empty;
            }

            public class ContactSubmissionGetList
            {
                public string? Keyword { get; set; }
                public string? FormType { get; set; }
                public string? Status { get; set; }
                public DateTime? FromDate { get; set; }
                public DateTime? ToDate { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 20;
            }

            public class ContactSubmissionUpdateStatus
            {
                public int SubmissionId { get; set; }
                public string Status { get; set; } = string.Empty;
                public string? AdminNote { get; set; }
                public string? UpdatedBy { get; set; }
            }

            public class ContactSubmissionDelete
            {
                public int SubmissionId { get; set; }
                public string? DeletedBy { get; set; }
            }
            #endregion
        }
    }
}
