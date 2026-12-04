using APIs.HomePage.Helpers;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Model.HomePage;
using Service.HomePage.IService;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace APIs.HomePage.Controllers
{
    /// <summary>
    /// Controller phục vụ các Endpoint API tương tác B2C dành cho End-User (Khách mua vé) trên HomePage.
    /// Bao gồm tương tác show, lịch biểu, đơn hàng, user profile, thanh toán/áp dụng khuyến mãi voucher...vv.
    /// </summary>
    [Route("v{version:apiVersion}/[action]")]
    [ApiController]
    [ApiVersion("1.0")]
    public class HomePageController : ControllerBase
    {
        private readonly IHomePageService homePageService;
        private readonly IConfiguration configuration;

        public HomePageController(IHomePageService homePageService, IConfiguration configuration)
        {
            this.homePageService = homePageService;
            this.configuration = configuration;
        }

        [HttpPost]
        [ValidateModel]
        public async Task<DataResponsive<GlobalSearchResponseModel>> GlobalSearch([FromBody] GlobalSearchRequestData request, CancellationToken cancellationToken)
        {
            return await homePageService.GlobalSearch(request, cancellationToken);
        }

        [HttpPost]
        [ValidateModel]
        public DataResponsive<HomePageConsultationModel> SubmitConsultation([FromBody] HomePageSubmitConsultationRequestData request)
        {
            return homePageService.SubmitConsultation(request);
        }

        /// <summary>
        /// Lấy nội dung Trang chủ; kiểm tra trạng thái từng nhóm khi IsPartial = true.
        /// </summary>
        [HttpPost]
        [ValidateModel]
        public async Task<DataResponsive<HomePageContentModel>> GetHomePageContent([FromBody] HomePageGetContentRequestData request, CancellationToken cancellationToken)
        {
            return await homePageService.GetHomePageContent(request, cancellationToken);
        }

        [HttpPost]
        public IActionResult SubmitTraining([FromBody] HomePageSubmitTrainingRequestData request)
        {
            if (!configuration.GetValue<bool>("Ticket:Local:Enabled")) return NotFound();
            Response.Headers.CacheControl = "no-store";
            request.IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            return Ok(homePageService.SubmitTraining(request));
        }

        [HttpPost]
        public async Task<IActionResult> GetAbout(CancellationToken cancellationToken)
        {
            if (!configuration.GetValue<bool>("Ticket:Local:Enabled")) return NotFound();
            Response.Headers.CacheControl = "no-store";
            var result = await homePageService.GetAbout(cancellationToken);
            return StatusCode(result.Status ? 200 : result.ResponseCode == EResponseCode.DATA_NOT_FOUND.Id ? 404 : 503, result);
        }



        /// <summary>
        /// Lấy danh sách Thumbnail các Show sắp diễn ra để hiển thị trên Carousel/Danh sách trang chủ B2C. Có Filter Category và Limit Record hiển thị.
        /// Cấu hình thuật toán Show có ít nhất 1 Cấu hình Ngày giờ Mở bán (Future OPEN_SALE schedule).
        /// </summary>
        /// <param name="request">Model bộ điều kiện tải trang chủ.</param>
        /// <returns>Danh sách Thẻ Box Model của Home Programs.</returns>
        [HttpPost]
        [OutputCache(PolicyName = "PublicCache", Duration = 60)]
        public async Task<DataResponsive<List<HomePageShowModel>>> GetHomeShows([FromBody] HomePageGetHomeShowsRequestData request)
        {
            return await homePageService.GetHomeShows(request);
        }

        /// <summary>
        /// Đăng nhập truy cập hệ thống trang My Account -> Trả về danh sách Lịch Sử Đơn Hàng Booking Invoice của tôi. Cung cấp Pagination PagingData.
        /// </summary>
        /// <param name="request">Model truy vấn chứa Authorization CustomerId và Page Params.</param>
        /// <returns>Paged Items List của My Orders Models.</returns>
        [HttpPost]
        [Authorize]
        public async Task<DataResponsive<PagingResponse<HomePageMyOrderModel>>> GetMyOrders([FromBody] HomePageGetMyOrdersRequestData request)
        {
            request.CustomerID = User.GetID();
            return await homePageService.GetMyOrders(request);
        }

        /// <summary>
        /// API Bảo mật Truy vấn Lấy thông tin Tài khoản Account Cá Nhân B2C theo UserId, UserCode, Email, Phone...
        /// Phục vụ view màn My Profile Info (Ẩn mật khẩu, Hiển thị Mask).
        /// </summary>
        /// <param name="request">Key thông tin Token User được yêu cầu truyền qua Object Req.</param>
        /// <returns>My Profile Model Đã Authenticated.</returns>
        [HttpPost]
        [Authorize]
        public async Task<DataResponsive<HomePageMyProfileModel>> GetMyProfile([FromBody] HomePageGetMyProfileRequestData request)
        {
            request.UserId = (int)User.GetID();
            return await homePageService.GetMyProfile(request);
        }

        /// <summary>
        /// Đi xuyên qua vào 1 Order Detail My Invoice, Xem chi tiết tập danh sách vé điện tử (My E-Tickets List) trong 1 đơn của KH B2C. Có QRCode kiểm soát.
        /// </summary>
        /// <param name="request">Yêu cầu với ID Order Đã thanh toán hợp lệ (Paid status check).</param>
        /// <returns>Array tập Collection Vé để gen QRCode Hash tại App khách.</returns>
        [HttpPost]
        [Authorize]
        public async Task<DataResponsive<List<HomePageMyTicketModel>>> GetMyTickets([FromBody] HomePageGetMyTicketsRequestData request)
        {
            request.CustomerID = User.GetID();
            return await homePageService.GetMyTickets(request);
        }

        [HttpPost]
        [Authorize]
        public async Task<DataResponsive<List<HomePageTicketDetailModel>>> GetTicketDetail([FromBody] HomePageGetTicketDetailRequestData request)
        {
            request.CustomerID = User.GetID();
            return await homePageService.GetTicketDetail(request);
        }

        [HttpPost]
        public async Task<DataResponsive<HomePageOrderGetByIdModel>> GetOrderById([FromBody] HomePageGetOrderByIdRequestData request)
        {
            if (!configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                return await homePageService.GetOrderById(request);
            }

            Response.Headers.CacheControl = "no-store";
            var userId = User.GetID();
            if (User.Identity?.IsAuthenticated != true || userId <= 0)
            {
                Response.StatusCode = StatusCodes.Status401Unauthorized;
                return new DataResponsive<HomePageOrderGetByIdModel>().returnData(EResponseCode.ACCESSTOKEN_INVALID);
            }

            var response = await homePageService.GetOrderById(request);
            if (response == null)
            {
                Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return new DataResponsive<HomePageOrderGetByIdModel>().returnData(EResponseCode.EXCEPTION);
            }
            if (response.ResponseCode == EResponseCode.DATA_NOT_FOUND.Id)
            {
                Response.StatusCode = StatusCodes.Status404NotFound;
                return new DataResponsive<HomePageOrderGetByIdModel>().returnData(EResponseCode.DATA_NOT_FOUND);
            }
            if (!response.Status || response.ResponseCode != EResponseCode.SUCCESS.Id)
            {
                return new DataResponsive<HomePageOrderGetByIdModel>().returnData(response.ResponseCode, response.Description);
            }
            if (response.Data == null || response.Data.CustomerID != userId)
            {
                Response.StatusCode = StatusCodes.Status404NotFound;
                return new DataResponsive<HomePageOrderGetByIdModel>().returnData(EResponseCode.DATA_NOT_FOUND);
            }

            return response;
        }

        /// <summary>
        /// Lấy full thông tin đơn hàng + danh sách vé chi tiết bằng OrderToken. 
        /// Sử dụng SP_Order_GetByToken + GetTicketDetail trong một request duy nhất.
        /// </summary>
        [HttpPost]
        public async Task<DataResponsive<HomePageOrderFullDetailModel>> GetOrderFullDetail([FromBody] HomePageGetOrderFullDetailRequestData request)
        {
            if (configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                Response.Headers.CacheControl = "no-store";
                Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return new DataResponsive<HomePageOrderFullDetailModel>().returnData(EResponseCode.FAIL, "Chức năng nhận vé qua liên kết chưa sẵn sàng trong chế độ local.");
            }
            return await homePageService.GetOrderFullDetail(request);
        }

        /// <summary>
        /// Phục vụ Web SEO và Routing vào Page Detail Theatrics Show. Cung cấp Full Context JSON Thông tin Lịch diễn mở bán, Trailer Youtube URL, Đạo diễn, Cast Performers...
        /// </summary>
        /// <param name="request">Query Data với URL Show ID Master.</param>
        /// <returns>Full JSON Layout Show Object Record Model.</returns>
        [HttpPost]
        public async Task<DataResponsive<HomePageShowDetailModel>> GetShowDetail([FromBody] HomePageGetShowDetailRequestData request)
        {
            return await homePageService.GetShowDetail(request);
        }



        /// <summary>
        /// Trả về 1 Slider Section cho UI B2C - Lấy danh sách Các Show Trạng Thái UPCOMING - Mới chỉ Config Banner Chưa có bất kỳ Lịch Biểu diễn nào được Cấu hình để Mở Bán Online (Coming Soon Teaser Page List Mode).
        /// </summary>
        /// <param name="request">Limit truyền vào giới hạn Take(x).</param>
        /// <returns>Mảng danh sách Trailer Upcoming Program items.</returns>
        [HttpPost]
        [OutputCache(PolicyName = "PublicCache", Duration = 60)]
        public async Task<DataResponsive<List<HomePageUpcomingShowModel>>> GetUpcomingShows([FromBody] HomePageGetUpcomingShowsRequestData request)
        {
            return await homePageService.GetUpcomingShows(request);
        }

        [HttpPost]
        public async Task<DataResponsive<List<HomePageScheduleCalendarPerformDateModel>>> GetScheduleCalendar([FromBody] HomePageGetScheduleCalendarRequestData request)
        {
            return await homePageService.GetScheduleCalendar(request);
        }



        [HttpGet]
        [OutputCache(PolicyName = "PublicCache", Duration = 60)]
        public async Task<DataResponsive<List<HomePageBannerModel>>> GetActiveBanners()
        {
            return await homePageService.GetActiveBanners();
        }
        [HttpPost]
        [OutputCache(PolicyName = "PublicCache", Duration = 60)]
        public async Task<DataResponsive<List<HomePageNewsModel>>> GetLatestNews([FromBody] HomePageGetLatestNewsRequestData request)
        {
            return await homePageService.GetLatestNews(request);
        }

        [HttpPost]
        public async Task<DataResponsive<List<HomePageNewsModel>>> GetMostViewedNews([FromBody] HomePageGetMostViewedNewsRequestData request, CancellationToken cancellationToken)
        {
            return await homePageService.GetMostViewedNews(request, cancellationToken);
        }

        [HttpPost]
        public async Task<DataResponsive<HomePageNewsDetailNavModel>> GetNewsById([FromBody] HomePageGetNewsByIdRequestData request)
        {
            return await homePageService.GetNewsById(request);
        }

        [HttpPost]
        public async Task<DataResponsive<PagingResponse<HomePageNewsModel>>> GetNewsList([FromBody] HomePageGetNewsListRequestData request)
        {
            return await homePageService.GetNewsList(request);
        }

        [HttpGet]
        public async Task<DataResponsive<List<HomePageNewsCategoryModel>>> GetNewsCategoryList()
        {
            return await homePageService.GetNewsCategoryList();
        }

        [HttpGet]
        [OutputCache(PolicyName = "PublicCache", Duration = 60)]
        public Task<DataResponsive<List<string>>> GetNewsSubTagList()
        {
            return homePageService.GetNewsSubTagList();
        }

        [HttpPost]
        public async Task<DataResponsive<PagingResponse<HomePageShowActiveModel>>> GetShowListActive([FromBody] HomePageGetShowListActiveRequestData request)
        {
            return await homePageService.GetShowListActive(request);
        }

        [HttpPost]
        public async Task<DataResponsive<List<HomePageShowDropdownModel>>> GetShowListForDropdown([FromBody] HomePageGetShowListForDropdownRequestData request)
        {
            return await homePageService.GetShowListForDropdown(request);
        }

        /// <summary>
        /// Lấy danh sách thể loại Show diễn cho bộ lọc trang Sản phẩm nghệ thuật.
        /// </summary>
        [HttpGet]
        [OutputCache(PolicyName = "PublicCache", Duration = 60)]
        public async Task<DataResponsive<List<HomePageShowCategoryModel>>> GetShowCategoryList()
        {
            return await homePageService.GetShowCategoryList();
        }

        /// <summary>
        /// Lấy danh sách Tỉnh/Thành có rạp cho ô Địa điểm trang Sản phẩm nghệ thuật.
        /// </summary>
        [HttpGet]
        [OutputCache(PolicyName = "PublicCache", Duration = 60)]
        public async Task<DataResponsive<List<HomePageLocationDropdownModel>>> GetLocationDropdown()
        {
            return await homePageService.GetLocationDropdown();
        }

        /// <summary>
        /// Lấy danh sách Rạp/Nhà hát cho ô Chọn rạp trang Sản phẩm nghệ thuật, lọc theo Tỉnh/Thành.
        /// </summary>
        [HttpPost]
        [OutputCache(PolicyName = "PublicCache", Duration = 60)]
        public async Task<DataResponsive<List<HomePageVenueDropdownModel>>> GetVenueDropdown([FromBody] HomePageGetVenueDropdownRequestData request)
        {
            return await homePageService.GetVenueDropdown(request);
        }

        [HttpGet]
        [OutputCache(PolicyName = "PublicCache", Duration = 3600)]
        public async Task<DataResponsive<HomePageContactModel>> GetContact()
        {
            return await homePageService.GetContact();
        }

        [HttpGet]
        [OutputCache(PolicyName = "PublicCache", Duration = 60)]
        public async Task<DataResponsive<List<HomePageStaffModel>>> GetStaffs()
        {
            return await homePageService.GetStaffs();
        }

        [HttpGet]
        [OutputCache(PolicyName = "PublicCache", Duration = 3600)]
        public async Task<DataResponsive<List<HomePageSponsorModel>>> GetSponsors()
        {
            return await homePageService.GetSponsors();
        }

        /// <summary>
        /// Lấy danh sách Banner Active theo mã trang (HOME, ABOUT, ART_PRODUCTS, SERVICES, NEWS).
        /// </summary>
        [HttpPost]
        [OutputCache(PolicyName = "PublicCache", Duration = 60)]
        public async Task<DataResponsive<List<HomePageBannerModel>>> GetActiveBannersByPage([FromBody] HomePageGetActiveBannersByPageRequestData request)
        {
            return await homePageService.GetActiveBannersByPage(request);
        }

        /// <summary>
        /// Lấy danh sách lĩnh vực hoạt động (trang Về chúng tôi).
        /// </summary>
        [HttpGet]
        [OutputCache(PolicyName = "PublicCache", Duration = 60)]
        public async Task<DataResponsive<List<HomePageBusinessSectorModel>>> GetBusinessSectors()
        {
            return await homePageService.GetBusinessSectors();
        }

        /// <summary>
        /// Lấy danh sách năng lực và chứng chỉ (trang Về chúng tôi).
        /// </summary>
        [HttpGet]
        [OutputCache(PolicyName = "PublicCache", Duration = 60)]
        public async Task<DataResponsive<List<HomePageSiteCapabilityModel>>> GetSiteCapabilities()
        {
            return await homePageService.GetSiteCapabilities();
        }
    }
}
