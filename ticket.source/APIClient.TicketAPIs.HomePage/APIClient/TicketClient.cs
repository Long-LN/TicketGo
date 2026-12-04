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
using System.Net.Http.Headers;
using System.Threading.Tasks;

namespace APIClient.TicketAPIs.HomePage.APIClient
{
    public class TicketClient : ITicketClient, IApiClient, IHttpClientConfigurable
    {
        private readonly string keyConfigURL = "APIClient:TicketHomePage";
        private readonly HttpClient httpClient;

        public TicketClient(HttpClient httpClient)
        {
            this.httpClient = httpClient;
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
        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.TicketScheduleItemPriceModel>>> GetItemsForSaleBySchedule(ClientRequest.CircusAPIs.TicketGetItemsForSaleRequest requestData)
        {
            var endpoint = $"v1.0/GetItemsForSaleBySchedule?ScheduleId={requestData.ScheduleId}";
            var responseData = await httpClient.GetAsync<DataResponsive<List<ClientResponse.CircusAPIs.TicketScheduleItemPriceModel>>>(endpoint);
            return responseData;
        }
        [LogParameter]
        public async Task<DataResponsive<ClientResponse.CircusAPIs.TicketScheduleDetailModel>> GetScheduleDetailForSale(ClientRequest.CircusAPIs.TicketGetScheduleDetailRequest requestData)
        {
            var endpoint = $"v1.0/GetScheduleDetailForSale?ScheduleId={requestData.ScheduleId}";
            var responseData = await httpClient.GetAsync<DataResponsive<ClientResponse.CircusAPIs.TicketScheduleDetailModel>>(endpoint);
            return responseData;
        }
        [LogParameter]
        public async Task<ClientResponse.CircusAPIs.TicketShowSeatMapResponse> GetShowSeatMap(ClientRequest.CircusAPIs.TicketGetShowSeatMapRequest request)
        {
            var res = await httpClient.GetAsync<ClientResponse.CircusAPIs.TicketShowSeatMapResponse>($"v1.0/GetShowSeatMap?ScheduleId={request.ScheduleId}");
            return res ?? new ClientResponse.CircusAPIs.TicketShowSeatMapResponse { ResponseCode = -99, Description = "API call failed" };
        }
        [LogParameter]
        public async Task<DataResponsive<List<ClientResponse.CircusAPIs.TicketShowSchedulesModel>>> GetShowSchedules(ClientRequest.CircusAPIs.TicketGetShowSchedulesRequest requestData)
        {
            var endpoint = $"v1.0/GetShowSchedules?ShowID={requestData.ShowID}";
            var responseData = await httpClient.GetAsync<DataResponsive<List<ClientResponse.CircusAPIs.TicketShowSchedulesModel>>>(endpoint);
            return responseData ?? new DataResponsive<List<ClientResponse.CircusAPIs.TicketShowSchedulesModel>> { ResponseCode = -99, Description = "API call failed" };
        }
        [LogParameter]
        public async Task<DataResponsive<ClientResponse.CircusAPIs.TicketCalculateVoucherResponse>> CalculateVoucher(ClientRequest.CircusAPIs.TicketCalculateVoucherRequest requestData)
        {
            var endpoint = "v1.0/CalculateVoucher";
            var responseData = await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.TicketCalculateVoucherResponse>>(requestData, endpoint);
            return responseData;
        }
        [LogParameter]
        public async Task<DataResponsive<bool>> RequestRefund(ClientRequest.CircusAPIs.TicketRequestRefundRequest requestData)
        {
            var endpoint = "v1.0/RequestRefund";
            var responseData = await httpClient.PostAsync<DataResponsive<bool>>(requestData, endpoint);
            return responseData;
        }
        [LogParameter]
        public async Task<DataResponsive<bool>> TrackAffiliateClick(ClientRequest.CircusAPIs.TicketAffiliateTrackClickRequest requestData)
        {
            var endpoint = "v1.0/TrackAffiliateClick";
            var responseData = await httpClient.PostAsync<DataResponsive<bool>>(requestData, endpoint);
            return responseData;
        }
        [LogParameter]
        public async Task<DataResponsive<ClientResponse.CircusAPIs.TicketAffiliateResolveShortLinkResponse>> ResolveAffiliateShortLink(ClientRequest.CircusAPIs.TicketAffiliateResolveShortLinkRequest requestData)
        {
            var endpoint = "v1.0/ResolveAffiliateShortLink";
            var responseData = await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.TicketAffiliateResolveShortLinkResponse>>(requestData, endpoint);
            return responseData;
        }
        [LogParameter]
        public async Task<DataResponsive<ClientResponse.CircusAPIs.TicketCheckoutResponse>> Checkout(ClientRequest.CircusAPIs.TicketCheckoutRequest requestData)
        {
            var endpoint = "v1.0/Checkout";
            var responseData = await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.TicketCheckoutResponse>>(requestData, endpoint);
            return responseData;
        }
    }
}
