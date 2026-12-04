using System;

namespace Model.HomePage
{


    /// <summary>
    /// Model Request API: Lấy danh sách Show sắp diễn ra trên trang chủ.
    /// </summary>
    public class HomePageGetHomeShowsRequestData
    {
        /// <summary>
        /// Số lượng bản ghi tối đa lấy ra để hiển thị.
        /// </summary>
        public int Limit { get; set; } = 10;

        /// <summary>
        /// ID danh mục muốn lọc (nếu có).
        /// </summary>
        public int? CategoryID { get; set; }
    }

    /// <summary>
    /// Model Request API: Lấy danh sách lịch sử đơn hàng của tôi.
    /// </summary>
    public class HomePageGetMyOrdersRequestData
    {
        /// <summary>
        /// ID thẻ khách hàng (bắt buộc).
        /// </summary>
        public long CustomerID { get; set; }

        /// <summary>
        /// Lọc theo trạng thái đơn hàng (PAID, FAIL, PENDING...).
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// Vị trí trang hiện tại (từ 1).
        /// </summary>
        public int PageIndex { get; set; } = 1;

        /// <summary>
        /// Số lượng item/record hiển thị trên 1 trang.
        /// </summary>
        public int PageSize { get; set; } = 10;
    }

    /// <summary>
    /// Model Request API: Lấy thông tin tài khoản My Profile.
    /// </summary>
    public class HomePageGetMyProfileRequestData
    {
        /// <summary>
        /// Tìm theo ID User hệ thống.
        /// </summary>
        public int? UserId { get; set; }
    }

    /// <summary>
    /// Model Request API: Lấy danh sách vé chi tiết trong 1 đơn hàng (My Tickets).
    /// </summary>
    public class HomePageGetMyTicketsRequestData
    {
        public long CustomerID { get; set; }
        public long OrderID { get; set; }
    }

    public class HomePageGetTicketDetailRequestData
    {
        public long CustomerID { get; set; }
        public long OrderID { get; set; }
    }

    /// <summary>
    /// Model Request API: Lấy chi tiết thông tin của 1 phim/show biểu diễn.
    /// </summary>
    public class HomePageGetShowDetailRequestData
    {
        /// <summary>
        /// Mã thẻ thông tin Show diễn cần xem.
        /// </summary>
        public int ShowID { get; set; }
    }

    /// <summary>
    /// Model Request API: Xem popup khung giờ lịch biểu diễn của 1 Show Online.
    /// </summary>
    public class HomePageGetShowSchedulesRequestData
    {
        /// <summary>
        /// ID đối tượng thẻ Master Show.
        /// </summary>
        public int ShowID { get; set; }
    }

    /// <summary>
    /// Model Request API: Danh sách Show "Coming Soon".
    /// </summary>
    public class HomePageGetUpcomingShowsRequestData
    {
        /// <summary>
        /// Số lượng Show giới hạn truy xuất.
        /// </summary>
        public int Limit { get; set; } = 8;
    }

    public class HomePageGetScheduleCalendarRequestData
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int? ShowID { get; set; }
    }



    public class HomePageGetShowListActiveRequestData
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

    public class HomePageGetVenueDropdownRequestData
    {
        public int? ProvinceId { get; set; }
    }





    public class HomePageGetMostViewedNewsRequestData
    {
        public bool ExcludeStandaloneCategories { get; set; }
        public int? Limit { get; set; } = 2;
        public int? CategoryID { get; set; }
    }

    public class HomePageGetLatestNewsRequestData
    {
        public int Limit { get; set; } = 4;
    }

    public class HomePageGetNewsByIdRequestData
    {
        public int ArticleID { get; set; }
    }

    public class HomePageGetNewsListRequestData
    {
        public bool NewsOnly { get; set; }
        public string? SubTag { get; set; }
        public bool ExcludeStandaloneCategories { get; set; }
        public int? CategoryID { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 12;
        public int? LimitPerCategory { get; set; }
    }

    public class HomePageGetShowListForDropdownRequestData
    {
        public string Keyword { get; set; }
    }

    public class HomePageGetActiveBannersByPageRequestData
    {
        public string PageCode { get; set; }
    }
}
