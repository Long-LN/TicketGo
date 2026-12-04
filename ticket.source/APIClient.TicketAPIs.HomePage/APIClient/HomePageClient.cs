using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Lib.Utils.Attributes;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

namespace APIClient.TicketAPIs.HomePage.APIClient
{
    public class HomePageClient : IHomePageClient, IApiClient, IHttpClientConfigurable
    {
        internal const string ContentClientName = "TicketHomePageContent";
        private readonly string keyConfigURL = "APIClient:TicketHomePage";
        private readonly HttpClient httpClient;
        private readonly IHttpClientFactory httpClientFactory;

        public HomePageClient(HttpClient httpClient, IHttpClientFactory httpClientFactory)
        {
            this.httpClient = httpClient;
            this.httpClientFactory = httpClientFactory;
        }

        public void Configure(HttpClient client, IConfiguration configuration)
        {
            var url = configuration.GetSection(keyConfigURL).Value;
            if (string.IsNullOrEmpty(url))
            {
                throw new InvalidOperationException($"{keyConfigURL}: URL is not configured.");
            }
            client.BaseAddress = new Uri(url);
        }
        public async Task<DataResponsive<ClientResponse.CircusAPIs.GlobalSearchResponseModel>> GlobalSearch(ClientRequest.CircusAPIs.GlobalSearchRequest requestData, CancellationToken cancellationToken = default)
        {
            return await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.GlobalSearchResponseModel>>(requestData, "v1.0/GlobalSearch", cancellationToken, logPayload: false);
        }

        public async Task<DataResponsive<ClientResponse.CircusAPIs.HomePageConsultationModel>> SubmitConsultation(ClientRequest.CircusAPIs.HomePageSubmitConsultation requestData)
        {
            return await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.HomePageConsultationModel>>(
                requestData,
                "v1.0/SubmitConsultation",
                logPayload: false);
        }

        public async Task<DataResponsive<ClientResponse.CircusAPIs.HomePageConsultationModel>> SubmitTraining(ClientRequest.CircusAPIs.HomePageSubmitTraining requestData)
        {
            return await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.HomePageConsultationModel>>(
                requestData, "v1.0/SubmitTraining", logPayload: false);
        }

        public async Task<DataResponsive<ClientResponse.CircusAPIs.HomePageAbout>> GetAbout(CancellationToken cancellationToken = default)
        {
            return await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.HomePageAbout>>(new { }, "v1.0/GetAbout", cancellationToken, logPayload: false);
        }

        [LogParameter]
        public async Task<DataResponsive<ClientResponse.CircusAPIs.HomePageContentModel>> GetHomePageContent(ClientRequest.CircusAPIs.HomePageGetContent requestData)
        {
            var endpoint = "v1.0/GetHomePageContent";
            using var contentClient = httpClientFactory.CreateClient(ContentClientName);
            return await contentClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.HomePageContentModel>>(requestData, endpoint);
        }

        [LogParameter]
        public async Task<DataResponsive<ClientResponse.CircusAPIs.HomePageCalculateVoucher>> CalculateVoucher(ClientRequest.CircusAPIs.HomePageCalculateVoucher requestData)
        {
            var endpoint = "v1.0/CalculateVoucher";
            var responseData = await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.HomePageCalculateVoucher>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageShowModel>>> GetHomeShows(ClientRequest.CircusAPIs.HomePageGetHomeShows requestData)
        {
            var endpoint = "v1.0/GetHomeShows";
            var responseData = await httpClient.PostAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageShowModel>>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<PagingResponse<ClientResponse.CircusAPIs.HomePageMyOrderModel>>> GetMyOrders(ClientRequest.CircusAPIs.HomePageGetMyOrders requestData)
        {
            var endpoint = "v1.0/GetMyOrders";
            var responseData = await httpClient.PostAsync<DataResponsive<PagingResponse<ClientResponse.CircusAPIs.HomePageMyOrderModel>>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<ClientResponse.CircusAPIs.HomePageMyProfileModel>> GetMyProfile(ClientRequest.CircusAPIs.HomePageGetMyProfile requestData)
        {
            var endpoint = "v1.0/GetMyProfile";
            var responseData = await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.HomePageMyProfileModel>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageMyTicketModel>>> GetMyTickets(ClientRequest.CircusAPIs.HomePageGetMyTickets requestData)
        {
            var endpoint = "v1.0/GetMyTickets";
            var responseData = await httpClient.PostAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageMyTicketModel>>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageTicketDetailModel>>> GetTicketDetail(ClientRequest.CircusAPIs.HomePageGetTicketDetail requestData)
        {
            var endpoint = "v1.0/GetTicketDetail";
            var responseData = await httpClient.PostAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageTicketDetailModel>>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter(WriteLogFull = true)]
        public async Task<DataResponsive<ClientResponse.CircusAPIs.HomePageOrderGetByIdModel>> GetOrderById(ClientRequest.CircusAPIs.HomePageGetOrderById requestData)
        {
            var endpoint = "v1.0/GetOrderById";
            var responseData = await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.HomePageOrderGetByIdModel>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<ClientResponse.CircusAPIs.HomePageOrderFullDetailModel>> GetOrderFullDetail(ClientRequest.CircusAPIs.HomePageGetOrderFullDetail requestData)
        {
            var endpoint = "v1.0/GetOrderFullDetail";
            var responseData = await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.HomePageOrderFullDetailModel>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<ClientResponse.CircusAPIs.HomePageShowDetailModel>> GetShowDetail(ClientRequest.CircusAPIs.HomePageGetShowDetail requestData)
        {
            var endpoint = "v1.0/GetShowDetail";
            var responseData = await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.HomePageShowDetailModel>>(requestData, endpoint);
            return responseData;
        }



        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageScheduleCalendarScheduleModel>>> GetScheduleCalendar(ClientRequest.CircusAPIs.HomePageGetScheduleCalendar requestData)
        {
            var endpoint = "v1.0/GetScheduleCalendar";
            var responseData = await httpClient.PostAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageScheduleCalendarScheduleModel>>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageUpcomingShowModel>>> GetUpcomingShows(ClientRequest.CircusAPIs.HomePageGetUpcomingShows requestData)
        {
            var endpoint = "v1.0/GetUpcomingShows";
            var responseData = await httpClient.PostAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageUpcomingShowModel>>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<bool>> RequestRefund(ClientRequest.CircusAPIs.HomePageRequestRefund requestData)
        {
            var endpoint = "v1.0/RequestRefund";
            var responseData = await httpClient.PostAsync<DataResponsive<bool>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<PagingResponse<ClientResponse.CircusAPIs.HomePageShowActiveModel>>> GetShowListActive(ClientRequest.CircusAPIs.HomePageGetShowListActive requestData)
        {
            var endpoint = "v1.0/GetShowListActive";
            var responseData = await httpClient.PostAsync<DataResponsive<PagingResponse<ClientResponse.CircusAPIs.HomePageShowActiveModel>>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageShowDropdownModel>>> GetShowListForDropdown(ClientRequest.CircusAPIs.HomePageGetShowListForDropdown requestData)
        {
            var endpoint = "v1.0/GetShowListForDropdown";
            var responseData = await httpClient.PostAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageShowDropdownModel>>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageShowCategoryModel>>> GetShowCategoryList()
        {
            var endpoint = "v1.0/GetShowCategoryList";
            var responseData = await httpClient.GetAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageShowCategoryModel>>>(endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageLocationDropdownModel>>> GetLocationDropdown()
        {
            var endpoint = "v1.0/GetLocationDropdown";
            var responseData = await httpClient.GetAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageLocationDropdownModel>>>(endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageVenueDropdownModel>>> GetVenueDropdown(ClientRequest.CircusAPIs.HomePageGetVenueDropdown requestData)
        {
            var endpoint = "v1.0/GetVenueDropdown";
            var responseData = await httpClient.PostAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageVenueDropdownModel>>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<bool>> Checkout(ClientRequest.CircusAPIs.HomePageCheckout requestData)
        {
            var endpoint = "v1.0/Checkout";
            var responseData = await httpClient.PostAsync<DataResponsive<bool>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageBannerModel>>> GetActiveBanners()
        {
            var endpoint = "v1.0/GetActiveBanners";
            var responseData = await httpClient.GetAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageBannerModel>>>(endpoint);
            return responseData;
        }

        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageNewsModel>>> GetMostViewedNews(ClientRequest.CircusAPIs.HomePageGetMostViewedNews requestData)
        {
            using var content = new StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(requestData), System.Text.Encoding.UTF8, "application/json");
            using var response = await httpClient.PostAsync("v1.0/GetMostViewedNews", content);
            response.EnsureSuccessStatusCode();
            return Newtonsoft.Json.JsonConvert.DeserializeObject<DataResponsive<List<ClientResponse.CircusAPIs.HomePageNewsModel>>>(await response.Content.ReadAsStringAsync());
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageNewsModel>>> GetLatestNews(ClientRequest.CircusAPIs.HomePageGetLatestNews requestData)
        {
            var endpoint = "v1.0/GetLatestNews";
            var responseData = await httpClient.PostAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageNewsModel>>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<ClientResponse.CircusAPIs.HomePageNewsDetailNavModel>> GetNewsById(ClientRequest.CircusAPIs.HomePageGetNewsById requestData)
        {
            var endpoint = "v1.0/GetNewsById";
            var responseData = await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.HomePageNewsDetailNavModel>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<PagingResponse<ClientResponse.CircusAPIs.HomePageNewsModel>>> GetNewsList(ClientRequest.CircusAPIs.HomePageGetNewsList requestData)
        {
            var endpoint = "v1.0/GetNewsList";
            var responseData = await httpClient.PostAsync<DataResponsive<PagingResponse<ClientResponse.CircusAPIs.HomePageNewsModel>>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageNewsCategoryModel>>> GetNewsCategoryList()
        {
            var endpoint = "v1.0/GetNewsCategoryList";
            var responseData = await httpClient.GetAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageNewsCategoryModel>>>(endpoint);
            return responseData;
        }

        public Task<DataResponsive<List<string>>> GetNewsSubTagList()
        {
            return httpClient.GetAsync<DataResponsive<List<string>>>("v1.0/GetNewsSubTagList");
        }

        [LogParameter]
        public async Task<DataResponsive<ClientResponse.CircusAPIs.HomePageContactModel>> GetContact()
        {
            var endpoint = "v1.0/GetContact";
            var responseData = await httpClient.GetAsync<DataResponsive<ClientResponse.CircusAPIs.HomePageContactModel>>(endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageStaffModel>>> GetStaffs()
        {
            var endpoint = "v1.0/GetStaffs";
            var responseData = await httpClient.GetAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageStaffModel>>>(endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageSponsorModel>>> GetSponsors()
        {
            var endpoint = "v1.0/GetSponsors";
            var responseData = await httpClient.GetAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageSponsorModel>>>(endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageBannerModel>>> GetActiveBannersByPage(ClientRequest.CircusAPIs.HomePageGetActiveBannersByPage requestData)
        {
            var endpoint = "v1.0/GetActiveBannersByPage";
            var responseData = await httpClient.PostAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageBannerModel>>>(requestData, endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageBusinessSectorModel>>> GetBusinessSectors()
        {
            var endpoint = "v1.0/GetBusinessSectors";
            var responseData = await httpClient.GetAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageBusinessSectorModel>>>(endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.HomePageSiteCapabilityModel>>> GetSiteCapabilities()
        {
            var endpoint = "v1.0/GetSiteCapabilities";
            var responseData = await httpClient.GetAsync<DataResponsive<List<ClientResponse.CircusAPIs.HomePageSiteCapabilityModel>>>(endpoint);
            return responseData;
        }

        [LogParameter]
        public async Task<DataResponsive<ClientResponse.CircusAPIs.ServiceSystemContentModel>> GetServiceSystemContent(ClientRequest.CircusAPIs.ServiceSystemListRequest requestData)
        {
            return await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.ServiceSystemContentModel>>(requestData, "v1.0/GetServiceSystemContent");
        }

        [LogParameter]
        public async Task<DataResponsive<PagingResponse<ClientResponse.CircusAPIs.SiteServiceModel>>> GetServiceSystemList(ClientRequest.CircusAPIs.ServiceSystemListRequest requestData)
        {
            return await httpClient.PostAsync<DataResponsive<PagingResponse<ClientResponse.CircusAPIs.SiteServiceModel>>>(requestData, "v1.0/GetServiceSystemList");
        }

        [LogParameter]
        public async Task<DataResponsive<ClientResponse.CircusAPIs.SiteServiceModel>> GetServiceSystemDetail(ClientRequest.CircusAPIs.ServiceSystemDetailRequest requestData)
        {
            return await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.SiteServiceModel>>(requestData, "v1.0/GetServiceSystemDetail");
        }
    }
}
