using Lib.Utils;
using Lib.Utils.Models;
using Model.HomePage;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Service.HomePage.IService
{
    /// <summary>
    /// Service Interface cung cấp các phương thức nghiệp vụ xử lý API B2C (HomePage) dành cho Người xem mua vé.
    /// </summary>
    public interface IHomePageService
    {
        Task<DataResponsive<GlobalSearchResponseModel>> GlobalSearch(GlobalSearchRequestData request, CancellationToken cancellationToken = default);
        DataResponsive<HomePageConsultationModel> SubmitConsultation(HomePageSubmitConsultationRequestData request);
        DataResponsive<HomePageConsultationModel> SubmitTraining(HomePageSubmitTrainingRequestData request);
        Task<DataResponsive<HomePageAbout>> GetAbout(CancellationToken cancellationToken = default);

        Task<DataResponsive<HomePageContentModel>> GetHomePageContent(HomePageGetContentRequestData request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Xử lý nghiệp vụ API load các Show/Vở diễn/Chương trình Đang Mở Bán để hiển thị ra trang chủ.
        /// </summary>
        /// <param name="request">Input limit số lượng record giới hạn và option lọc bộ Category môn nghệ thuật</param>
        /// <returns>Đối tượng DataResponsive với danh sách Model Item thông tin cơ bản của bộ Card Poster Shows</returns>
        Task<DataResponsive<List<HomePageShowModel>>> GetHomeShows(HomePageGetHomeShowsRequestData request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Khách hàng B2C đang đăng nhập lấy lịch sử các đơn hàng mua vé (Invoice Order History).
        /// </summary>
        /// <param name="request">Object Request cho phép Paging và Filtering Order's State</param>
        /// <returns>List Response các Ticket Orders được bọc trong Paging Component Model Items</returns>
        Task<DataResponsive<PagingResponse<HomePageMyOrderModel>>> GetMyOrders(HomePageGetMyOrdersRequestData request);

        /// <summary>
        /// Cho phép người gọi fetch thông tin Profile của tài khoản End-User (My Account).
        /// Dùng query Parameter 1 trong 4 điều kiện khóa duy nhất.
        /// </summary>
        /// <param name="request">Model chứa user/email/phone filter keys</param>
        /// <returns>DataResponsive trả dữ liệu Full Name, Contact info, DOB User</returns>
        Task<DataResponsive<HomePageMyProfileModel>> GetMyProfile(HomePageGetMyProfileRequestData request);

        /// <summary>
        /// Trả về bộ chi tiết danh sách vé E-Ticket đi kèm bên trong 1 Đơn hàng (dành kết xuất QR Code CheckIn Gate Barcode).
        /// </summary>
        /// <param name="request">Yêu cầu với Mã chứng minh Order và Customer.</param>
        /// <returns>Mảng dữ liệu List vé, Hash code, Trạng thái từng loại ghế Seat.</returns>
        Task<DataResponsive<List<HomePageMyTicketModel>>> GetMyTickets(HomePageGetMyTicketsRequestData request);
        Task<DataResponsive<List<HomePageTicketDetailModel>>> GetTicketDetail(HomePageGetTicketDetailRequestData request);
        Task<DataResponsive<HomePageOrderGetByIdModel>> GetOrderById(HomePageGetOrderByIdRequestData request);
        Task<DataResponsive<HomePageOrderFullDetailModel>> GetOrderFullDetail(HomePageGetOrderFullDetailRequestData request);

        /// <summary>
        /// Cung cấp EndPoint Page Load Landing Info Trang Chi Tiết Show Biểu Diễn với đầy đủ Media, Gallery, Arrays JSON Data...
        /// </summary>
        /// <param name="request">Truy vấn theo Id Master của Theatric Show</param>
        /// <returns>DataResponsive với Full Detail Layout Content Record (Rich text html editor, Image lists slider...)</returns>
        Task<DataResponsive<HomePageShowDetailModel>> GetShowDetail(HomePageGetShowDetailRequestData request, CancellationToken cancellationToken = default);


        /// <summary>
        /// Hook Service danh sách list "Xê-Ri" Show chuẩn bị Ra Mắt "Coming soon", chưa hề cấu hình mở Seat Map Bán.
        /// Hiển thị băng Banner Teaser/Trailer tò mò cho user.
        /// </summary>
        /// <param name="request">Tham số truy vấn giới hạn số luồng Record</param>
        /// <returns>List Model Banner Slider Upcoming Teaser Collection.</returns>
        Task<DataResponsive<List<HomePageUpcomingShowModel>>> GetUpcomingShows(HomePageGetUpcomingShowsRequestData request, CancellationToken cancellationToken = default);

        Task<DataResponsive<PagingResponse<HomePageShowActiveModel>>> GetShowListActive(HomePageGetShowListActiveRequestData request);
        Task<DataResponsive<List<HomePageShowDropdownModel>>> GetShowListForDropdown(HomePageGetShowListForDropdownRequestData request);
        Task<DataResponsive<List<HomePageShowCategoryModel>>> GetShowCategoryList();
        Task<DataResponsive<List<HomePageLocationDropdownModel>>> GetLocationDropdown();
        Task<DataResponsive<List<HomePageVenueDropdownModel>>> GetVenueDropdown(HomePageGetVenueDropdownRequestData request);
        Task<DataResponsive<List<HomePageBannerModel>>> GetActiveBanners(CancellationToken cancellationToken = default);
        Task<DataResponsive<List<HomePageScheduleCalendarPerformDateModel>>> GetScheduleCalendar(HomePageGetScheduleCalendarRequestData request);

        Task<DataResponsive<List<HomePageNewsModel>>> GetMostViewedNews(HomePageGetMostViewedNewsRequestData request, CancellationToken cancellationToken = default);
        Task<DataResponsive<List<HomePageNewsModel>>> GetLatestNews(HomePageGetLatestNewsRequestData request, CancellationToken cancellationToken = default);
        Task<DataResponsive<HomePageNewsDetailNavModel>> GetNewsById(HomePageGetNewsByIdRequestData request);
        Task<DataResponsive<PagingResponse<HomePageNewsModel>>> GetNewsList(HomePageGetNewsListRequestData request);
        Task<DataResponsive<List<HomePageNewsCategoryModel>>> GetNewsCategoryList();
        Task<DataResponsive<List<string>>> GetNewsSubTagList();
        Task<DataResponsive<HomePageContactModel>> GetContact();
        Task<DataResponsive<List<HomePageStaffModel>>> GetStaffs();
        Task<DataResponsive<List<HomePageSponsorModel>>> GetSponsors(CancellationToken cancellationToken = default);
        Task<DataResponsive<List<HomePageSitePartnerModel>>> GetSitePartners(CancellationToken cancellationToken = default);
        Task<DataResponsive<List<HomePageBannerModel>>> GetActiveBannersByPage(HomePageGetActiveBannersByPageRequestData request, CancellationToken cancellationToken = default);
        Task<DataResponsive<List<HomePageBusinessSectorModel>>> GetBusinessSectors();
        Task<DataResponsive<List<HomePageSiteCapabilityModel>>> GetSiteCapabilities();
        Task<DataResponsive<ServiceSystemContentModel>> GetServiceSystemContent(ServiceSystemListRequestData request, CancellationToken cancellationToken = default);
        Task<DataResponsive<PagingResponse<SiteServiceModel>>> GetServiceSystemList(ServiceSystemListRequestData request, CancellationToken cancellationToken = default);
        Task<DataResponsive<SiteServiceModel>> GetServiceSystemDetail(ServiceSystemDetailRequestData request, CancellationToken cancellationToken = default);
    }
}
