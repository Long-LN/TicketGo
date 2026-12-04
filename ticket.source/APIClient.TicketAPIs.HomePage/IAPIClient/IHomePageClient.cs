using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Lib.Utils.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace APIClient.TicketAPIs.HomePage.IAPIClient
{
    public interface IHomePageClient
    {
        Task<DataResponsive<ClientResponse.CircusAPIs.GlobalSearchResponseModel>> GlobalSearch(ClientRequest.CircusAPIs.GlobalSearchRequest requestData, CancellationToken cancellationToken = default);
        Task<DataResponsive<ClientResponse.CircusAPIs.HomePageConsultationModel>> SubmitConsultation(ClientRequest.CircusAPIs.HomePageSubmitConsultation requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.HomePageConsultationModel>> SubmitTraining(ClientRequest.CircusAPIs.HomePageSubmitTraining requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.HomePageAbout>> GetAbout(CancellationToken cancellationToken = default);

        Task<DataResponsive<ClientResponse.CircusAPIs.ServiceSystemContentModel>> GetServiceSystemContent(ClientRequest.CircusAPIs.ServiceSystemListRequest requestData);
        Task<DataResponsive<PagingResponse<ClientResponse.CircusAPIs.SiteServiceModel>>> GetServiceSystemList(ClientRequest.CircusAPIs.ServiceSystemListRequest requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.SiteServiceModel>> GetServiceSystemDetail(ClientRequest.CircusAPIs.ServiceSystemDetailRequest requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.HomePageContentModel>> GetHomePageContent(ClientRequest.CircusAPIs.HomePageGetContent requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.HomePageCalculateVoucher>> CalculateVoucher(ClientRequest.CircusAPIs.HomePageCalculateVoucher requestData);
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageShowModel>>> GetHomeShows(ClientRequest.CircusAPIs.HomePageGetHomeShows requestData);
        Task<DataResponsive<PagingResponse<ClientResponse.CircusAPIs.HomePageMyOrderModel>>> GetMyOrders(ClientRequest.CircusAPIs.HomePageGetMyOrders requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.HomePageMyProfileModel>> GetMyProfile(ClientRequest.CircusAPIs.HomePageGetMyProfile requestData);
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageMyTicketModel>>> GetMyTickets(ClientRequest.CircusAPIs.HomePageGetMyTickets requestData);
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageTicketDetailModel>>> GetTicketDetail(ClientRequest.CircusAPIs.HomePageGetTicketDetail requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.HomePageOrderGetByIdModel>> GetOrderById(ClientRequest.CircusAPIs.HomePageGetOrderById requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.HomePageOrderFullDetailModel>> GetOrderFullDetail(ClientRequest.CircusAPIs.HomePageGetOrderFullDetail requestData);

        Task<DataResponsive<ClientResponse.CircusAPIs.HomePageShowDetailModel>> GetShowDetail(ClientRequest.CircusAPIs.HomePageGetShowDetail requestData);

        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageScheduleCalendarScheduleModel>>> GetScheduleCalendar(ClientRequest.CircusAPIs.HomePageGetScheduleCalendar requestData);
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageUpcomingShowModel>>> GetUpcomingShows(ClientRequest.CircusAPIs.HomePageGetUpcomingShows requestData);
        Task<DataResponsive<bool>> RequestRefund(ClientRequest.CircusAPIs.HomePageRequestRefund requestData);
        Task<DataResponsive<PagingResponse<ClientResponse.CircusAPIs.HomePageShowActiveModel>>> GetShowListActive(ClientRequest.CircusAPIs.HomePageGetShowListActive requestData);

        Task<DataResponsive<bool>> Checkout(ClientRequest.CircusAPIs.HomePageCheckout requestData);
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageBannerModel>>> GetActiveBanners();
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageNewsModel>>> GetMostViewedNews(ClientRequest.CircusAPIs.HomePageGetMostViewedNews requestData);
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageNewsModel>>> GetLatestNews(ClientRequest.CircusAPIs.HomePageGetLatestNews requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.HomePageNewsDetailNavModel>> GetNewsById(ClientRequest.CircusAPIs.HomePageGetNewsById requestData);
        Task<DataResponsive<PagingResponse<ClientResponse.CircusAPIs.HomePageNewsModel>>> GetNewsList(ClientRequest.CircusAPIs.HomePageGetNewsList requestData);
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageNewsCategoryModel>>> GetNewsCategoryList();
        Task<DataResponsive<List<string>>> GetNewsSubTagList();
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageShowDropdownModel>>> GetShowListForDropdown(ClientRequest.CircusAPIs.HomePageGetShowListForDropdown requestData);
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageShowCategoryModel>>> GetShowCategoryList();
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageLocationDropdownModel>>> GetLocationDropdown();
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageVenueDropdownModel>>> GetVenueDropdown(ClientRequest.CircusAPIs.HomePageGetVenueDropdown requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.HomePageContactModel>> GetContact();
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageStaffModel>>> GetStaffs();
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageSponsorModel>>> GetSponsors();
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageBannerModel>>> GetActiveBannersByPage(ClientRequest.CircusAPIs.HomePageGetActiveBannersByPage requestData);
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageBusinessSectorModel>>> GetBusinessSectors();
        Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageSiteCapabilityModel>>> GetSiteCapabilities();
    }
}
