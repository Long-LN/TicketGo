using Lib.Utils.Models;
using System;
using System.Collections.Generic;

namespace APIClient.TicketAPIs.HomePage.Models
{
    public partial class ClientResponse
    {
        public partial class CircusAPIs
        {
            public class HomePageCalculateVoucher
            {
                public long? VoucherID { get; set; }
                public long DiscountAmount { get; set; }
            }

            public class HomePageShowModel
            {
                public int? DisplayScheduleId { get; set; }
                public string? ScheduleStatus { get; set; }
                public string? ScheduleStatusLabel { get; set; }
                public bool CanBook { get; set; }
                public string? TargetAudience { get; set; }
                public int? NearestScheduleId { get; set; }
                public int ShowID { get; set; }
                public string ShowCode { get; set; }
                public string ShowName { get; set; }
                public string ListCategoryName { get; set; }
                public string Description { get; set; }
                public string ShortDescription { get; set; }
                public string PosterUrl { get; set; }
                public string AvatarUrl { get; set; }
                public int? Duration { get; set; }
                public string Status { get; set; }
                public long? MinPrice { get; set; }
                public int OpenSaleScheduleCount { get; set; }
                /// <summary>
                /// Lịch diễn sắp diễn ra sớm nhất còn đang online cho khách.
                /// </summary>
                public DateTime? NearestScheduleTime { get; set; }
            }

            public class HomePageMyOrderModel
            {
                public long OrderID { get; set; }
                public string PaymentCode { get; set; }
                public string ShowName { get; set; }
                public int? Duration { get; set; }
                public DateTime ScheduleTime { get; set; }
                public DateTime OrderTime { get; set; }
                public long SubtotalAmount { get; set; }
                public long DiscountAmount { get; set; }
                public long TotalAmount { get; set; }
                public string Status { get; set; }
                public int TotalTickets { get; set; }
            }

            public class HomePageMyProfileModel
            {
                public int UserId { get; set; }
                public string UserCode { get; set; }
                public string Fullname { get; set; }
                public string Email { get; set; }
                public string Phone { get; set; }
                public DateTime? DoB { get; set; }
                public byte? Gender { get; set; }
                public DateTime? CreateAt { get; set; }
            }

            public class HomePageMyTicketModel
            {
                public long OrderID { get; set; }
                public string PaymentCode { get; set; }
                public string ShowName { get; set; }
                public string HallName { get; set; }
                public DateTime ScheduleTime { get; set; }
                public DateTime OrderTime { get; set; }
                public long TotalAmount { get; set; }
                public string Status { get; set; }
                public int? TicketCount { get; set; }
            }

            public class HomePageTicketDetailModel
            {
                public long OrderID { get; set; }
                public string PaymentCode { get; set; }
                public DateTime OrderTime { get; set; }
                public long TotalAmount { get; set; }
                public long DiscountAmount { get; set; }
                public string OrderStatus { get; set; }
                public string PaymentMethod { get; set; }
                public string ShowName { get; set; }
                public string HallName { get; set; }
                public DateTime ScheduleTime { get; set; }
                public DateTime? ScheduleEndTime { get; set; }
                public long TicketID { get; set; }
                public string QRCodeHash { get; set; }
                public short CheckInStatus { get; set; }
                public DateTime? CheckInTime { get; set; }
                public string RowName { get; set; }
                public int SeatNumber { get; set; }
                public string SeatLabel { get; set; }
                public string SeatTypeName { get; set; }
                public string SeatTypeColor { get; set; }
                public long? BasePrice { get; set; }
                public long? SeatDiscount { get; set; }
                public long? FinalPrice { get; set; }
            }

            public class HomePageOrderGetByIdModel
            {
                public long OrderID { get; set; }
                public string TransCode_Gateway { get; set; }
                public string PaymentCode { get; set; }
                public long? CustomerID { get; set; }
                public string CustomerName { get; set; }
                public string CustomerPhone { get; set; }
                public string CustomerEmail { get; set; }
                public int ScheduleId { get; set; }
                public int ShowID { get; set; }
                public string ShowName { get; set; }
                public string HallName { get; set; }
                public DateTime ScheduleTime { get; set; }
                public DateTime? ScheduleEndTime { get; set; }
                public DateTime? CheckInOpenTime { get; set; }
                public DateTime OrderTime { get; set; }
                public string PaymentMethod { get; set; }
                public int? PartnerId { get; set; }
                public string PartnerName { get; set; }
                public long SubtotalAmount { get; set; }
                public long DiscountAmount { get; set; }
                public long TotalAmount { get; set; }
                public string Status { get; set; }
                public DateTime? HoldExpiredAt { get; set; }
                public string Reason { get; set; }
                public string PartnerNote { get; set; }
                public DateTime? UpdatedAt { get; set; }
                public string TicketsJSON { get; set; }
                public string AffCode { get; set; }
            }

            public class HomePageOrderByTokenModel
            {
                public long OrderID { get; set; }
                public string TransCode_Gateway { get; set; }
                public string PaymentCode { get; set; }
                public DateTime OrderTime { get; set; }
                public long TotalAmount { get; set; }
                public long DiscountAmount { get; set; }
                public long SubtotalAmount { get; set; }
                public string OrderStatus { get; set; }
                public string PaymentMethod { get; set; }
                public string CustomerName { get; set; }
                public string CustomerPhone { get; set; }
                public string CustomerEmail { get; set; }
                public string ShowName { get; set; }
                public string HallName { get; set; }
                public DateTime ScheduleTime { get; set; }
                public DateTime? ScheduleEndTime { get; set; }
                public int? TicketCount { get; set; }
                public DateTime? CheckInFromTime { get; set; }
                public DateTime? CheckInToTime { get; set; }
            }

            public class HomePageOrderFullDetailModel
            {
                public HomePageOrderByTokenModel Order { get; set; }
                public List<HomePageTicketDetailModel> Tickets { get; set; }
            }

            public class HomePageScheduleCalendarPerformDateModel
            {
                public DateTime PerformDate { get; set; }
                public int ScheduleCount { get; set; }
            }

            public class HomePageScheduleCalendarScheduleModel
            {
                public int ScheduleId { get; set; }
                public int ShowID { get; set; }
                public string ShowName { get; set; }
                public string PosterUrl { get; set; }
                public string AvatarUrl { get; set; }
                public DateTime StartTime { get; set; }
                public DateTime EndTime { get; set; }
                public DateTime? OpenSaleTime { get; set; }
                public DateTime? CloseSaleTime { get; set; }
                public int AvailableSeats { get; set; }
                public long? MinPrice { get; set; }
                public int? Duration { get; set; }
            }


            public class HomePageShowDetailModel
            {
                public int? DisplayScheduleId { get; set; }
                public string? ScheduleStatus { get; set; }
                public string? ScheduleStatusLabel { get; set; }
                public bool CanBook { get; set; }
                public string? TargetAudience { get; set; }
                public string? NearestHallName { get; set; }
                public List<string> HallNames { get; set; } = new();
                public int ShowID { get; set; }
                public string ShowCode { get; set; }
                public string ShowName { get; set; }
                public string Description { get; set; }
                public string ShortDescription { get; set; }
                public int? Duration { get; set; }
                public string PosterUrl { get; set; }
                public string AvatarUrl { get; set; }
                public string TrailerUrl { get; set; }
                public string Director { get; set; }
                public string Performers { get; set; }
                public string Status { get; set; }
                public DateTime? ExpectedStartDate { get; set; }
                public DateTime? ExpectedEndDate { get; set; }
                public DateTime? NearestScheduleTime { get; set; }
                public long? MinPrice { get; set; }
                /// <summary>
                /// Array List mảng Image URLs (Carousel bộ sưu tập ảnh Gallery).
                /// </summary>
                public List<string> GalleryData { get; set; }
                public List<HomePageShowCategoryModel> CategoryData { get; set; }
                public string SubTitle { get; set; }
                public string Producer { get; set; }
                public string SuitableVenue { get; set; }
                public string WorkOrigin { get; set; }
                public List<HomePageShowCoreValueModel> CoreValuesData { get; set; }
                public List<HomePageShowRoleModel> RolesData { get; set; }
                public bool IsOpenSale { get; set; }
            }

            public class HomePageShowCoreValueModel
            {
                public string Text { get; set; }
                public string Icon { get; set; }
            }

            public class HomePageShowRoleModel
            {
                public string Icon { get; set; }
                public string Title { get; set; }
                public string Content { get; set; }
            }

            public class HomePageShowSchedulesModel
            {
                public int ShowID { get; set; }
                public string ShowName { get; set; }
                public string Description { get; set; }
                public string ShortDescription { get; set; }
                public int? Duration { get; set; }
                public string PosterUrl { get; set; }
                public string AvatarUrl { get; set; }
                public string TrailerUrl { get; set; }
                public string Director { get; set; }
                public string Performers { get; set; }
                public string Status { get; set; }
                public DateTime? ExpectedStartDate { get; set; }
                public DateTime? ExpectedEndDate { get; set; }
                public object GalleryData { get; set; }
                public object SchedulesData { get; set; }
            }

            public class HomePageUpcomingShowModel
            {
                public int ShowID { get; set; }
                public string ShowCode { get; set; }
                public string ShowName { get; set; }
                public string ShortDescription { get; set; }
                public string PosterUrl { get; set; }
                public string AvatarUrl { get; set; }
                public int? Duration { get; set; }
                public DateTime? ExpectedStartDate { get; set; }
                public DateTime? ExpectedEndDate { get; set; }
                public string Status { get; set; }
            }

            public class HomePageShowActiveModel
            {
                public int ShowID { get; set; }
                public string ShowCode { get; set; }
                public string ShowName { get; set; }
                public string ShortDescription { get; set; }
                public string AvatarUrl { get; set; }
                public string PosterUrl { get; set; }
                public int? Duration { get; set; }
                public string Status { get; set; }
                public string TargetAudience { get; set; }
                public string Director { get; set; }
                public string Performers { get; set; }
                public DateTime? NextShowTime { get; set; }
                public string VenueName { get; set; }
                public string VenueAddr { get; set; }
                public string ProvinceName { get; set; }
                public int OpenSaleScheduleCount { get; set; }
                public long? MinPrice { get; set; }
            }

            public class HomePageBannerModel
            {
                public string? Title { get; set; }
                public string? Slogan { get; set; }
                public string? Description { get; set; }
                public string? ButtonText { get; set; }
                public string? ButtonUrl { get; set; }
                public string? BannerShape { get; set; }
                public string? PatternImageUrl { get; set; }
                public string? BannerType { get; set; }
                public string? VideoUrl { get; set; }
                public int BannerID { get; set; }
                public string BannerName { get; set; }
                public int Position { get; set; }
                public string ImageUrl { get; set; }
                public string RedirectUrl { get; set; }
            }
            public class HomePageNewsModel
            {
                public string? SubTag { get; set; }
                public int ArticleID { get; set; }
                public int? CategoryID { get; set; }
                public string CategoryName { get; set; }
                public string Title { get; set; }
                public string Description { get; set; }
                public string ThumbnailUrl { get; set; }
                public string Slug { get; set; }
                public DateTime? PublishedAt { get; set; }
                public string CreatedBy { get; set; }
                public long ViewCount { get; set; }
            }

            public class HomePageNewsDetailModel
            {
                public int ArticleID { get; set; }
                public int? CategoryID { get; set; }
                public string CategoryName { get; set; }
                public string Title { get; set; }
                public string Description { get; set; }
                public string ThumbnailUrl { get; set; }
                public string ContentHTML { get; set; }
                public string SeoTitle { get; set; }
                public string SeoDescription { get; set; }
                public string SeoKeyword { get; set; }
                public string SeoImage { get; set; }
                public DateTime? PublishedAt { get; set; }
            }

            public class HomePageNewsNextPrevModel
            {
                public int ArticleID { get; set; }
                public string Title { get; set; }
                public string ThumbnailUrl { get; set; }
            }

            public class HomePageNewsDetailNavModel
            {
                public HomePageNewsDetailModel Article { get; set; }
                public HomePageNewsNextPrevModel PrevArticle { get; set; }
                public HomePageNewsNextPrevModel NextArticle { get; set; }
            }

            public class HomePageNewsCategoryModel
            {
                public int CategoryID { get; set; }
                public string CategoryName { get; set; }
                public int ArticleCount { get; set; }
            }

            public class HomePageShowCategoryModel
            {
                public int CategoryID { get; set; }
                public string CategoryName { get; set; }
                public int ShowCount { get; set; }
            }

            public class HomePageLocationDropdownModel
            {
                public int? ProvinceId { get; set; }
                public string ProvinceName { get; set; }
                public string RawProvinceName { get; set; }
                public string Code { get; set; }
                public string Type { get; set; }
                public int TotalVenues { get; set; }
                public int ActiveShowCount { get; set; }
            }

            public class HomePageVenueDropdownModel
            {
                public int VenueID { get; set; }
                public string VenueName { get; set; }
                public string VenueAddr { get; set; }
                public int? ProvinceId { get; set; }
                public string ProvinceName { get; set; }
                public int TotalHalls { get; set; }
                public int ActiveShowCount { get; set; }
            }

            public class HomePageShowDropdownModel
            {
                public int ShowID { get; set; }
                public string ShowCode { get; set; }
                public string ShowName { get; set; }
                public string Status { get; set; }
                public string PosterUrl { get; set; }
                public string AvatarUrl { get; set; }
                public string ShortDescription { get; set; }
            }

            public class HomePageContactModel
            {
                public string Representative { get; set; }
                public string Phone { get; set; }
                public string Fax { get; set; }
                public string Email { get; set; }
                public string Address { get; set; }
                public string LinkGMap { get; set; }
                public DateTime? UpdatedAt { get; set; }
            }

            public class HomePageStaffModel
            {
                public int StaffID { get; set; }
                public string FullName { get; set; }
                public string Title { get; set; }
                public int DisplayOrder { get; set; }
                public string AvatarUrl { get; set; }
                public string Description { get; set; }
            }

            public class HomePageSponsorModel
            {
                public int SponsorID { get; set; }
                public string SponsorName { get; set; }
                public string LogoUrl { get; set; }
            }

            public class HomePageBusinessSectorModel
            {
                public int SectorId { get; set; }
                public int? Position { get; set; }
                public string Icon { get; set; }
                public string Title { get; set; }
                public string Description { get; set; }
                public string LinkCta { get; set; }
            }

            public class HomePageSiteCapabilityModel
            {
                public int CapabilityId { get; set; }
                public int? Position { get; set; }
                public string Icon { get; set; }
                public string Title { get; set; }
                public string Description { get; set; }
                public string LinkCta { get; set; }
            }
        }
    }
}
