using DataAccess.Ticket.DTO;
using System.Collections.Generic;

namespace DataAccess.Ticket.DAO
{
    /// <summary>
    /// Interface Data Access Object kết nối và truy xuất cơ sở dữ liệu cho các Stored Procedure của HomePage (B2C) API.
    /// </summary>
    public interface IHomePageDAO
    {
        Task<GlobalSearchResultDto> GlobalSearchAsync(GlobalSearchRequest request, CancellationToken cancellationToken);
        HomePageSubmitConsultationResponse SubmitConsultation(HomePageSubmitConsultationRequest request);
        HomePageSubmitConsultationResponse SubmitTraining(HomePageSubmitTrainingRequest request);
        Task<HomePageAboutDTO?> GetAboutAsync(CancellationToken cancellationToken);
        Task<CareerApplicationCreateResponse> SubmitCareerApplicationAsync(CareerApplicationCreateRequest request, CancellationToken cancellationToken);

        // Cancellable queries for the aggregate; existing endpoints keep their synchronous query path.
        Task<List<HomePageBannerDto>> GetActiveBannersAsync(CancellationToken cancellationToken);
        Task<List<HomePageShowDto>> GetHomeShowsAsync(HomePageGetHomeShowsRequest request, CancellationToken cancellationToken);
        Task<List<HomePageUpcomingShowDto>> GetUpcomingShowsAsync(HomePageGetUpcomingShowsRequest request, CancellationToken cancellationToken);
        Task<HomePageShowDetailDto> GetShowDetailAsync(HomePageGetShowDetailRequest request, CancellationToken cancellationToken);
        Task<HomePageScheduleListDto> GetShowSchedulesAsync(int showId, CancellationToken cancellationToken);
        Task<List<HomePageNewsDto>> GetMostViewedNewsAsync(HomePageGetMostViewedNewsRequest request, CancellationToken cancellationToken);
        Task<List<HomePageNewsDto>> GetLatestNewsAsync(HomePageGetLatestNewsRequest request, CancellationToken cancellationToken);
        Task<List<HomePageSponsorDto>> GetSponsorsAsync(CancellationToken cancellationToken);
        Task<List<HomePageSitePartnerDto>> GetSitePartnersAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Lấy danh sách các Show sắp diễn ra để hiển thị trên trang chủ B2C có ít nhất 1 lịch diễn tương lai mở bán.
        /// </summary>
        /// <param name="request">DTO điều kiện Filter về Limit tải thông tin Show và mã ngành Category.</param>
        /// <returns>Danh sách thông tin các Show hiển thị B2C.</returns>
        List<HomePageShowDto> GetHomeShows(HomePageGetHomeShowsRequest request);

        /// <summary>
        /// Lấy danh sách lịch sử mua vé đơn hàng của thẻ cá nhân B2C.
        /// </summary>
        /// <param name="request">Bộ điều kiện tìm kiếm, Pagination và Order Status.</param>
        /// <param name="totalRecords">Tổng số bản ghi đơn mua vé thoả mãn bộ lọc.</param>
        /// <returns>Danh sách Entity Dto lịch sử mua vé theo trang (Page Index Limit).</returns>
        List<HomePageMyOrderDto> GetMyOrders(HomePageGetMyOrdersRequest request, out int totalRecords);

        /// <summary>
        /// Lấy thông tin tài khoản Profile B2C theo các parameter định danh duy nhất (UserId, UserCode, Email, Phone).
        /// </summary>
        /// <param name="request">Điều kiện truy vấn một trong Parameter.</param>
        /// <returns>Thông tin Model Profile đã được truy vấn.</returns>
        HomePageMyProfileDto GetMyProfile(HomePageGetMyProfileRequest request);

        /// <summary>
        /// Xem chi tiết danh sách vé trong 1 đơn hàng của KH B2C thực tế và CheckIn, QRCode Hash, ...
        /// </summary>
        /// <param name="request">Yêu cầu với Mã Customer ID và Order ID.</param>
        /// <param name="responseCode">Out ra output mã phản hồi xử lý logic SP.</param>
        /// <param name="responseMessage">Out ra output chuỗi msg thông báo hiển thị cho ng dùng nếu gặp lỗi.</param>
        /// <returns>Array mảng List thông tin vé.</returns>
        List<HomePageMyTicketDto> GetMyTickets(HomePageGetMyTicketsRequest request, out int responseCode, out string responseMessage);

        /// <summary>
        /// Xem chi tiết vé trong đơn
        /// </summary>
        List<HomePageTicketDetailDto> GetTicketDetail(HomePageGetTicketDetailRequest request, out int responseCode, out string responseMessage);

        /// <summary>
        /// Lấy thông tin chi tiết của 1 Show để hiển thị trên màn chi tiết B2C (Description, Thumbnail, MediaUrl, Artists..v.v).
        /// </summary>
        /// <param name="request">ID Show.</param>
        /// <returns>Model Show Detail đóng gói JSON Object lồng chứa Images và Category.</returns>
        HomePageShowDetailDto GetShowDetail(HomePageGetShowDetailRequest request);



        /// <summary>
        /// Lấy danh sách các Show UPCOMING - Chưa có bất kỳ Schedule/lịch diễn biểu diễn nào từng được Cấu hình Mở Bán Online.
        /// </summary>
        /// <param name="request">Thông số truyền giới hạn TOP Record limit.</param>
        /// <returns>Mảng Return Show báo chuẩn bị Coming Soon.</returns>
        List<HomePageUpcomingShowDto> GetUpcomingShows(HomePageGetUpcomingShowsRequest request);

        /// <summary>
        /// Lấy danh sách Show diễn đang mở bán (UPCOMING/RUNNING có lịch ACTIVE).
        /// </summary>
        List<HomePageShowActiveDto> GetShowListActive(HomePageGetShowListActiveRequest request, out int totalRecords, out int responseCode, out string responseMessage);

        /// <summary>
        /// Lấy danh sách Show cho search dropdown.
        /// </summary>
        List<HomePageShowDropdownDto> GetShowListForDropdown(HomePageGetShowListForDropdownRequest request, out int responseCode, out string responseMessage);

        /// <summary>
        /// Lấy danh sách thể loại Show diễn làm bộ lọc trang Sản phẩm nghệ thuật.
        /// </summary>
        List<HomePageShowCategoryDto> GetShowCategoryList(out int responseCode, out string responseMessage);

        /// <summary>
        /// Lấy danh sách Tỉnh/Thành có rạp đang hoạt động cho ô Địa điểm trang Sản phẩm nghệ thuật.
        /// </summary>
        List<HomePageLocationDropdownDto> GetLocationDropdown(out int totalRecords, out int responseCode, out string responseMessage);

        /// <summary>
        /// Lấy danh sách Rạp/Nhà hát cho ô Chọn rạp trang Sản phẩm nghệ thuật, lọc theo Tỉnh/Thành.
        /// </summary>
        List<HomePageVenueDropdownDto> GetVenueDropdown(HomePageGetVenueDropdownRequest request, out int totalRecords, out int responseCode, out string responseMessage);

        /// <summary>
        /// Lấy danh sách Banner Active cho trang chủ carousel, sắp xếp theo Position.
        /// </summary>
        List<HomePageBannerDto> GetActiveBanners();

        /// <summary>
        /// Lấy danh sách tin tức mới nhất hiển thị trên module News.
        /// </summary>
        List<HomePageNewsDto> GetLatestNews(HomePageGetLatestNewsRequest request);

        /// <summary>
        /// Lấy chi tiết bài viết tin tức kèm theo bài trước đó/sau đó.
        /// </summary>
        HomePageGetNewsByIdResponse GetNewsById(HomePageGetNewsByIdRequest request);

        /// <summary>
        /// Lấy danh sách tin tức theo chuyên mục phân trang.
        /// </summary>
        List<HomePageNewsDto> GetNewsList(HomePageGetNewsListRequest request, out int totalRecords);
        List<HomePageNewsDto> GetNewsPageList(HomePageGetNewsListRequest request, out int totalRecords);
        List<HomePageNewsCategoryDto> GetNewsPageCategories();

        /// <summary>
        /// Lấy danh sách chuyên mục tin tức có bài viết hợp lệ để hiển thị Menu/Filter.
        /// </summary>
        List<HomePageNewsCategoryDto> GetNewsCategoryList();

        /// <summary>
        /// Lấy danh sách lịch diễn theo tháng/năm.
        /// </summary>
        List<HomePageScheduleCalendarDto2> GetScheduleCalendar(HomePageGetScheduleCalendarRequest request, out int responseCode, out string responseMessage);

        /// <summary>
        /// Lấy thông tin liên hệ.
        /// </summary>
        HomePageContactDto GetContact();

        /// <summary>
        /// Lấy danh sách lãnh đạo / nhân viên.
        /// </summary>
        List<HomePageStaffDto> GetStaffs();

        /// <summary>
        /// Lấy danh sách đối tác / nhà tài trợ.
        /// </summary>
        List<HomePageSponsorDto> GetSponsors();

        /// <summary>
        /// Lấy danh sách Banner Active theo mã trang (HOME, ABOUT, ART_PRODUCTS, SERVICES, NEWS).
        /// </summary>
        List<HomePageBannerDto> GetActiveBannersByPage(HomePageGetActiveBannersByPageRequest request);

        /// <summary>
        /// Lấy danh sách lĩnh vực hoạt động đang hiển thị.
        /// </summary>
        List<HomePageBusinessSectorDto> GetBusinessSectors();

        /// <summary>
        /// Lấy danh sách năng lực và chứng chỉ đang hiển thị.
        /// </summary>
        List<HomePageSiteCapabilityDto> GetSiteCapabilities();
        Task<List<SiteServiceDto>> GetSiteServicesAsync(CancellationToken cancellationToken);
        Task<List<HomePageBannerDto>> GetActiveBannersByPageAsync(HomePageGetActiveBannersByPageRequest request, CancellationToken cancellationToken);
    }
}
