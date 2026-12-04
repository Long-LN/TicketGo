using Lib.Utils;
using System;
using System.Collections.Generic;

namespace DataAccess.Ticket.DTO
{

    // ============================================
    // DTOs for SP_B2C_GetHomeShows
    // ============================================

    /// <summary>
    /// DTO yÃªu cáº§u láº¥y danh sÃ¡ch cÃ¡c Show sáº¯p diá»…n ra trÃªn trang chá»§.
    /// </summary>
    public class HomePageGetHomeShowsRequest
    {
        /// <summary>
        /// Sá»‘ lÆ°á»£ng Show giá»›i háº¡n tráº£ vá».
        /// </summary>
        public int Limit { get; set; } = 10;

        /// <summary>
        /// ID danh má»¥c (náº¿u cÃ³ lá»c).
        /// </summary>
        public int? CategoryID { get; set; }
    }

    /// <summary>
    /// DTO thÃ´ng tin cÆ¡ báº£n cá»§a Show hiá»ƒn thá»‹ trÃªn trang chá»§.
    /// </summary>
    public class HomePageShowDto
    {
        /// <summary>
        /// ID cá»§a Show.
        /// </summary>
        public int ShowID { get; set; }

        /// <summary>
        /// MÃ£ Ä‘á»‹nh danh cá»§a Show.
        /// </summary>
        public string ShowCode { get; set; }

        /// <summary>
        /// TÃªn Show biá»ƒu diá»…n.
        /// </summary>
        public string ShowName { get; set; }
        public string ShortDescription { get; set; }
        public string ListCategoryName { get; set; }
        public string? TargetAudience { get; set; }
        public int? NearestScheduleId { get; set; }

        /// <summary>
        /// MÃ´ táº£ tÃ³m táº¯t vá» Show.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// URL áº¢nh baner/poster.
        /// </summary>
        public string PosterUrl { get; set; }

        /// <summary>
        /// URL áº¢nh Ä‘áº¡i diá»‡n.
        /// </summary>
        public string AvatarUrl { get; set; }

        /// <summary>
        /// Thá»i lÆ°á»£ng biá»ƒu diá»…n dá»± kiáº¿n (PhÃºt).
        /// </summary>
        public int? Duration { get; set; }

        /// <summary>
        /// Tráº¡ng thÃ¡i cá»§a Show (Äang hiá»ƒn thá»‹, Äang má»Ÿ bÃ¡n).
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// GiÃ¡ vÃ© tháº¥p nháº¥t cá»§a Show.
        /// </summary>
        public long? MinPrice { get; set; }

        /// <summary>
        /// Sá»‘ lÆ°á»£ng lá»‹ch chiáº¿u Ä‘ang Ä‘Æ°á»£c Má»Ÿ BÃ¡n (OPEN_SALE).
        /// </summary>
        public int OpenSaleScheduleCount { get; set; }

        /// <summary>
        /// Thá»i gian lá»‹ch diá»…n gáº§n nháº¥t
        /// </summary>
        public DateTime? NearestScheduleTime { get; set; }
    }

    // ============================================
    // DTOs for SP_B2C_GetMyOrders
    // ============================================

    /// <summary>
    /// DTO yÃªu cáº§u láº¥y danh sÃ¡ch lá»‹ch sá»­ mua vÃ© cá»§a khÃ¡ch hÃ ng B2C.
    /// </summary>
    public class HomePageGetMyOrdersRequest
    {
        /// <summary>
        /// ID cá»§a khÃ¡ch hÃ ng Ä‘ang Ä‘Äƒng nháº­p.
        /// </summary>
        public long CustomerID { get; set; }

        /// <summary>
        /// Tráº¡ng thÃ¡i Ä‘Æ¡n hÃ ng muá»‘n lá»c (TÃ¹y chá»n).
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// Trang hiá»‡n táº¡i cá»§a káº¿t quáº£ phÃ¢n trang (Báº¯t Ä‘áº§u tá»« 1).
        /// </summary>
        public int PageIndex { get; set; }

        /// <summary>
        /// KÃ­ch thÆ°á»›c dá»¯ liá»‡u má»™t trang.
        /// </summary>
        public int PageSize { get; set; }
    }

    /// <summary>
    /// DTO thÃ´ng tin má»™t Ä‘Æ¡n hÃ ng trong lá»‹ch sá»­ mua vÃ©.
    /// </summary>
    public class HomePageMyOrderDto
    {
        /// <summary>
        /// ID cá»§a Ä‘Æ¡n mua.
        /// </summary>
        public long OrderID { get; set; }

        /// <summary>
        /// MÃ£ code thanh toÃ¡n.
        /// </summary>
        public string PaymentCode { get; set; }

        /// <summary>
        /// TÃªn Show Ä‘Æ°á»£c mua trong Ä‘Æ¡n nÃ y.
        /// </summary>
        public string ShowName { get; set; }
        public int? Duration { get; set; }

        /// <summary>
        /// Thá»i gian cá»§a lá»‹ch biá»ƒu diá»…n.
        /// </summary>
        public DateTime ScheduleTime { get; set; }

        /// <summary>
        /// Thá»i gian táº¡o Ä‘Æ¡n.
        /// </summary>
        public DateTime OrderTime { get; set; }

        /// <summary>
        /// Tá»•ng tiá»n vÃ© táº¡m tÃ­nh.
        /// </summary>
        public long SubtotalAmount { get; set; }

        /// <summary>
        /// Tiá»n khÃ¡ch Ä‘Æ°á»£c chiáº¿t kháº¥u/giáº£m giÃ¡.
        /// </summary>
        public long DiscountAmount { get; set; }

        /// <summary>
        /// Tá»•ng tiá»n thanh toÃ¡n thá»±c táº¿ cá»§a Ä‘Æ¡n hÃ ng.
        /// </summary>
        public long TotalAmount { get; set; }

        /// <summary>
        /// Tráº¡ng thÃ¡i Ä‘Æ¡n (PAID, FAIL, PENDING_REFUND...).
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// Tá»•ng sá»‘ lÆ°á»£ng vÃ© Ä‘Ã£ mua trong Ä‘Æ¡n.
        /// </summary>
        public int TotalTickets { get; set; }
    }

    // ============================================
    // DTOs for SP_B2C_GetMyProfile
    // ============================================

    /// <summary>
    /// DTO yÃªu cáº§u láº¥y thÃ´ng tin há»“ sÆ¡ tÃ i khoáº£n B2C.
    /// </summary>
    public class HomePageGetMyProfileRequest
    {
        /// <summary>
        /// ID cá»§a ngÆ°á»i dÃ¹ng.
        /// </summary>
        public int? UserId { get; set; }

        /// <summary>
        /// System UserCode Ä‘á»‹nh danh tÃ i khoáº£n.
        /// </summary>
        public string UserCode { get; set; }

        /// <summary>
        /// System Username / Account name.
        /// </summary>
        public string Username { get; set; }
    }

    /// <summary>
    /// DTO Tráº£ vá» há»“ sÆ¡ thÃ´ng tin cÃ¡ nhÃ¢n.
    /// </summary>
    public class HomePageMyProfileDto : BaseActionResponse
    {
        /// <summary>
        /// ID tÃ i khoáº£n.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// MÃ£ Ä‘á»‹nh danh account há»‡ thá»‘ng.
        /// </summary>
        public string UserCode { get; set; }

        /// <summary>
        /// Há» vÃ  tÃªn khÃ¡ch hÃ ng.
        /// </summary>
        public string Fullname { get; set; }

        /// <summary>
        /// Äá»‹a chá»‰ email khÃ¡ch hÃ ng.
        /// </summary>
        public string Email { get; set; }

        /// <summary>
        /// Sá»‘ Ä‘iá»‡n thoáº¡i Ä‘Äƒng nháº­p/liÃªn láº¡c.
        /// </summary>
        public string Phone { get; set; }

        /// <summary>
        /// NgÃ y thÃ¡ng nÄƒm sinh.
        /// </summary>
        public DateTime? DoB { get; set; }

        /// <summary>
        /// Giá»›i tÃ­nh: 1 - Nam, 0 - Ná»¯, KhÃ¡c - ChÆ°a khai bÃ¡o.
        /// </summary>
        public byte? Gender { get; set; }

        /// <summary>
        /// Thá»i Ä‘iá»ƒm Ä‘Äƒng kÃ½ tÃ i khoáº£n.
        /// </summary>
        public DateTime? CreateAt { get; set; }
    }

    // ============================================
    // DTOs for SP_B2C_GetMyTickets
    // ============================================

    /// <summary>
    /// DTO YÃªu cáº§u xem chi tiáº¿t danh sÃ¡ch vÃ© trong má»™t Ä‘Æ¡n hÃ ng.
    /// </summary>
    public class HomePageGetMyTicketsRequest
    {
        /// <summary>
        /// ID cá»§a khÃ¡ch hÃ ng chá»§ sá»Ÿ há»¯u Ä‘Æ¡n.
        /// </summary>
        public long CustomerID { get; set; }

        /// <summary>
        /// ID cá»§a ÄÆ¡n HÃ ng.
        /// </summary>
        public long OrderID { get; set; }
    }

    /// <summary>
    /// DTO chi tiáº¿t má»™t chiáº¿c vÃ© trong Ä‘Æ¡n.
    /// </summary>
    public class HomePageMyTicketDto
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

    // ============================================
    // DTOs for SP_B2C_GetTicketDetail
    // ============================================

    public class HomePageGetTicketDetailRequest
    {
        public long CustomerID { get; set; }
        public long OrderID { get; set; }
    }

    public class HomePageTicketDetailDto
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


    // ============================================
    // DTOs for SP_B2C_GetShowDetail
    // ============================================

    /// <summary>
    /// DTO yÃªu cáº§u thÃ´ng tin chi tiáº¿t má»™t Show.
    /// </summary>
    public class HomePageGetShowDetailRequest
    {
        /// <summary>
        /// ID tháº» Show truyá»n vÃ o.
        /// </summary>
        public int ShowID { get; set; }
    }

    /// <summary>
    /// ThÃ´ng tin chi tiáº¿t má»™t Show, Ä‘Ã³ng gÃ³i sáºµn nhiá»u thÃ´ng tin JSON.
    /// </summary>
    public class HomePageShowDetailDto : BaseActionResponse
    {
        public string? TargetAudience { get; set; }
        public string? NearestHallName { get; set; }
        public List<HomePageShowVenueDto> ScheduleVenues { get; set; } = new();
        /// <summary>
        /// ID tháº» Show.
        /// </summary>
        public int ShowID { get; set; }

        /// <summary>
        /// Code chá»¯.
        /// </summary>
        public string ShowCode { get; set; }

        /// <summary>
        /// TÃªn hiá»ƒn thá»‹ ngÆ°á»i xem.
        /// </summary>
        public string ShowName { get; set; }

        /// <summary>
        /// Content ná»™i dung dÃ i dáº¡ng HTML.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// TÃ³m táº¯t mÃ´ táº£ vá» tháº» Show.
        /// </summary>
        public string ShortDescription { get; set; }

        /// <summary>
        /// Thá»i lÆ°á»£ng biá»ƒu diá»…n chuáº©n (phÃºt).
        /// </summary>
        public int? Duration { get; set; }

        /// <summary>
        /// URL banner Show/Poster.
        /// </summary>
        public string PosterUrl { get; set; }

        /// <summary>
        /// URL Thumb vuÃ´ng Ä‘áº¡i diá»‡n danh sÃ¡ch.
        /// </summary>
        public string AvatarUrl { get; set; }

        /// <summary>
        /// URL Youtube Trailer náº¿u cÃ³.
        /// </summary>
        public string TrailerUrl { get; set; }

        /// <summary>
        /// TÃªn Ä‘áº¡o diá»…n chÆ°Æ¡ng trÃ¬nh.
        /// </summary>
        public string Director { get; set; }

        /// <summary>
        /// Danh sÃ¡ch chuá»—i tÃªn cÃ¡c nghá»‡ sÄ© ná»•i báº­t biá»ƒu diá»…n.
        /// </summary>
        public string Performers { get; set; }

        /// <summary>
        /// TÃ¬nh tráº¡ng vÃ© trá»±c tuyáº¿n online.
        /// </summary>
        public string Status { get; set; }
        public DateTime? NearestScheduleTime { get; set; }

        /// <summary>
        /// Thá»i gian dá»± kiáº¿n buá»•i diá»…n Ä‘áº§u cá»§a Show.
        /// </summary>
        public DateTime? ExpectedStartDate { get; set; }

        /// <summary>
        /// Thá»i lÆ°á»£ng dá»± kiáº¿n buá»•i diá»…n cuá»‘i cá»§a Show.
        /// </summary>
        public DateTime? ExpectedEndDate { get; set; }

        /// <summary>
        /// Má»©c vÃ© giÃ¡ ráº» nháº¥t Ä‘Æ°á»£c bÃ¡n online.
        /// </summary>
        public long? MinPrice { get; set; }

        /// <summary>
        /// Chuá»—i JSON Ä‘á»‹nh dáº¡ng lÆ°u bá»™ máº£ng url Image cá»§a Show Gallery, sáº½ deserialize.
        /// </summary>
        public string GalleryJson { get; set; }

        /// <summary>
        /// Chuá»—i JSON Ä‘á»‹nh dáº¡ng lÆ°u máº£ng cÃ¡c id/tÃªn Category cá»§a Show.
        /// </summary>
        public string CategoryJson { get; set; }

        /// <summary>
        /// Chuá»—i JSON Ä‘á»‹nh dáº¡ng lÆ°u cÃ¡c Lá»‹ch diá»…n má»Ÿ ra sáº¯p tá»›i.
        /// </summary>
        public string SchedulesJson { get; set; }

        public string SubTitle { get; set; }
        public string Producer { get; set; }
        public string SuitableVenue { get; set; }
        public string WorkOrigin { get; set; }
        public string CoreValuesJson { get; set; }
        public string RolesJson { get; set; }
    }

    // ============================================
    // DTOs for SP_B2C_GetUpcomingShows
    // ============================================

    /// <summary>
    /// DTO YÃªu cáº§u láº¥y thÃ´ng tin Show upcoming chÆ°a bÃ¡n vÃ© bao giá».
    /// </summary>
    public class HomePageGetUpcomingShowsRequest
    {
        /// <summary>
        /// Sá»‘ lÆ°á»£ng dÃ²ng giá»›i háº¡n danh sÃ¡ch sáº¯p diá»…n.
        /// </summary>
        public int Limit { get; set; } = 8;
    }

    /// <summary>
    /// DTO Show upcoming bÃ¡o hiá»‡u coming soon.
    /// </summary>
    public class HomePageUpcomingShowDto
    {
        /// <summary>
        /// ID Master.
        /// </summary>
        public int ShowID { get; set; }

        /// <summary>
        /// Code text master.
        /// </summary>
        public string ShowCode { get; set; }

        /// <summary>
        /// TÃªn thÃ´ng tin sáº¯p xáº¿p ra máº¯t.
        /// </summary>
        public string ShowName { get; set; }

        /// <summary>
        /// DÃ²ng Text gÃ¢y TÃ² mÃ² (Short Description).
        /// </summary>
        public string ShortDescription { get; set; }

        /// <summary>
        /// URL banner teaser.
        /// </summary>
        public string PosterUrl { get; set; }

        /// <summary>
        /// URL áº£nh vuÃ´ng thumb teaser.
        /// </summary>
        public string AvatarUrl { get; set; }

        /// <summary>
        /// Thá»i lÆ°á»£ng dá»± phÃ²ng sáº¯p tá»›i.
        /// </summary>
        public int? Duration { get; set; }

        /// <summary>
        /// Dá»± kiáº¿n open sáº¯p Ä‘Æ°á»£c cáº­p nháº­t.
        /// </summary>
        public DateTime? ExpectedStartDate { get; set; }

        /// <summary>
        /// Dá»± kiáº¿n káº¿t thÃºc Ä‘á»£t.
        /// </summary>
        public DateTime? ExpectedEndDate { get; set; }

        /// <summary>
        /// Cáº¥u hÃ¬nh UPCOMING.
        /// </summary>
        public string Status { get; set; }
    }

    // ============================================
    // DTOs for SP_Show_GetList_Active
    // ============================================

    /// <summary>
    /// B2C YÃªu cáº§u láº¥y danh sÃ¡ch Show Ä‘ang má»Ÿ bÃ¡n.
    /// </summary>
    public class HomePageGetShowListActiveRequest
    {
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 12;
        public int? CategoryID { get; set; }
        public string Keyword { get; set; }
        public int? ProvinceId { get; set; }
        public int? VenueId { get; set; }
        public DateTime? ShowDate { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class HomePageShowActiveDto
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

    // ============================================
    // DTOs for SP_Show_GetListForDropdown
    // ============================================

    public class HomePageGetShowListForDropdownRequest
    {
        public string Keyword { get; set; }
    }

    public class HomePageShowDropdownDto
    {
        public int ShowID { get; set; }
        public string ShowCode { get; set; }
        public string ShowName { get; set; }
        public string Status { get; set; }
        public string PosterUrl { get; set; }
        public string AvatarUrl { get; set; }
        public string ShortDescription { get; set; }
    }

    // ============================================
    // DTOs for SP_Banner_GetActive
    // ============================================

    public class HomePageBannerDto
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

    public class HomePageScheduleListDto : BaseActionResponse
    {
        public List<ShowScheduleDropdownResponse> Schedules { get; set; } = new();
    }

    // RS2 of SP_B2C_GetShowDetail in the public SP specification.
    public class HomePageShowVenueDto
    {
        public int? ScheduleId { get; set; }
        public DateTime StartTime { get; set; }
        public string? HallName { get; set; }
        public int AvailableSeats { get; set; }
    }

    // ============================================
    // DTOs for SP_News_GetLatest
    // ============================================

    public class HomePageGetMostViewedNewsRequest
    {
        public int? Limit { get; set; } = 2;
        public int? CategoryID { get; set; }
    }

    public class HomePageGetLatestNewsRequest
    {
        public int Limit { get; set; } = 4;
    }

    public class HomePageNewsDto
    {
        public string? SubTag { get; set; }
        public int ArticleID { get; set; }
        public int? CategoryID { get; set; }
        public string CategoryName { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string ThumbnailUrl { get; set; }
        public string Slug { get; set; }
        public DateTime PublishedAt { get; set; }
        public string CreatedBy { get; set; }
        public long ViewCount { get; set; }
    }

    // ============================================
    // DTOs for SP_News_GetById
    // ============================================

    public class HomePageGetNewsByIdRequest
    {
        public int ArticleID { get; set; }
    }

    public class HomePageNewsDetailDto
    {
        public int ArticleID { get; set; }
        public int? CategoryID { get; set; }
        public string CategoryName { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string ThumbnailUrl { get; set; }
        public string ContentHTML { get; set; }
        public DateTime PublishedAt { get; set; }
    }

    public class HomePageNewsNextPrevDto
    {
        public int ArticleID { get; set; }
        public string Title { get; set; }
        public string ThumbnailUrl { get; set; }
    }

    public class HomePageGetNewsByIdResponse : BaseActionResponse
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
        public DateTime PublishedAt { get; set; }

        public int? PrevArticleID { get; set; }
        public string PrevTitle { get; set; }
        public string PrevThumbnailUrl { get; set; }

        public int? NextArticleID { get; set; }
        public string NextTitle { get; set; }
        public string NextThumbnailUrl { get; set; }
    }

    // ============================================
    // DTOs for SP_News_GetList
    // ============================================

    public class HomePageGetNewsListRequest
    {
        public string? SubTag { get; set; }
        public int? CategoryID { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 12;
        public int? LimitPerCategory { get; set; }
    }

    // ============================================
    // DTOs for SP_NewsCategory_GetList
    // ============================================

    public class HomePageNewsCategoryDto
    {
        public string? SubTags { get; set; }
        public int CategoryID { get; set; }
        public string CategoryName { get; set; }
        public int ArticleCount { get; set; }
    }

    // ============================================
    // DTOs for SP_ShowCategory_GetList
    // ============================================

    public class HomePageShowCategoryDto
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; }
        public int ShowCount { get; set; }
    }

    // ============================================
    // DTOs for SP_B2C_Location_GetDropdown
    // ============================================

    public class HomePageLocationDropdownDto
    {
        public int? ProvinceId { get; set; }
        public string ProvinceName { get; set; }
        public string RawProvinceName { get; set; }
        public string Code { get; set; }
        public string Type { get; set; }
        public int TotalVenues { get; set; }
        public int ActiveShowCount { get; set; }
    }

    // ============================================
    // DTOs for SP_B2C_Venue_GetDropdown
    // ============================================

    public class HomePageGetVenueDropdownRequest
    {
        public int? ProvinceId { get; set; }
    }

    public class HomePageVenueDropdownDto
    {
        public int VenueID { get; set; }
        public string VenueName { get; set; }
        public string VenueAddr { get; set; }
        public int? ProvinceId { get; set; }
        public string ProvinceName { get; set; }
        public int TotalHalls { get; set; }
        public int ActiveShowCount { get; set; }
    }

    public class ShowGalleryInfo
    {
        public int ImageID { get; set; }
        public string ImageUrl { get; set; }
        public int DisplayOrder { get; set; }
    }

    public class ShowSeatMapInfo
    {
        public int SeatID { get; set; }
        public string RowName { get; set; }
        public int SeatNumber { get; set; }
        public bool IsEven { get; set; }
        public bool IsFront { get; set; }
        public string SeatType { get; set; }
        public string Color { get; set; }
        public int CurrentPrice { get; set; }
        public string SeatStatus { get; set; }
        public double Pos_X { get; set; }
        public double Pos_Y { get; set; }
        public double Height { get; set; }
    }

    // ============================================
    // DTOs for SP_B2C_GetScheduleCalendar
    // ============================================

    public class HomePageGetScheduleCalendarRequest
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int? ShowID { get; set; }
    }

    public class HomePageScheduleCalendarDto1
    {
        public DateTime? PerformDate { get; set; }
        public int? ScheduleCount { get; set; }
    }

    public class HomePageScheduleCalendarDto2
    {
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public DateTime OpenSaleTime { get; set; }
        public DateTime CloseSaleTime { get; set; }
        public int ScheduleId { get; set; }
        public int ShowID { get; set; }
        public int AvailableSeats { get; set; }
        public long MinPrice { get; set; }
        public string ShowName { get; set; }
        public int? Duration { get; set; }
        public string PosterUrl { get; set; }
        public string AvatarUrl { get; set; }
    }

    public class HomePageStaffDto
    {
        public int StaffID { get; set; }
        public string FullName { get; set; }
        public string Title { get; set; }
        public int DisplayOrder { get; set; }
        public string AvatarUrl { get; set; }
        public string Description { get; set; }
    }

    public class HomePageSponsorDto
    {
        public int SponsorID { get; set; }
        public string SponsorName { get; set; }
        public string LogoUrl { get; set; }
    }

    // ============================================
    // DTOs for SP_Banner_GetActiveByPage
    // ============================================

    public class HomePageGetActiveBannersByPageRequest
    {
        public string PageCode { get; set; }
    }

    // ============================================
    // DTOs for SP_BusinessSector_GetAll
    // ============================================

    public class HomePageBusinessSectorDto
    {
        public int SectorId { get; set; }
        public int? Position { get; set; }
        public string Icon { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string LinkCta { get; set; }
    }

    // ============================================
    // DTOs for SP_SiteCapability_GetAll
    // ============================================

    public class HomePageSiteCapabilityDto
    {
        public int CapabilityId { get; set; }
        public int? Position { get; set; }
        public string Icon { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string LinkCta { get; set; }
    }
}
