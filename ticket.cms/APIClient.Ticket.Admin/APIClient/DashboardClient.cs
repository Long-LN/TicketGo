using APIClient.Ticket.Admin.IAPIClient;
using Lib.Utils;
using Lib.Utils.Extentions;
using Microsoft.Extensions.Configuration;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace APIClient.Ticket.Admin.APIClient
{
    public class DashboardClient : IDashboardClient, IApiClient, IHttpClientConfigurable
    {
        private const string KeyConfigUrl = "APIClient:TicketAPIsAdmin";
        private readonly HttpClient httpClient;

        public DashboardClient(HttpClient httpClient)
        {
            this.httpClient = httpClient;
        }

        public void Configure(HttpClient client, IConfiguration configuration)
        {
            var url = configuration.GetSection(KeyConfigUrl).Value;
            if (string.IsNullOrEmpty(url))
            {
                throw new InvalidOperationException($"{KeyConfigUrl}: URL is not configured.");
            }

            client.BaseAddress = new Uri(url);
        }

        public async Task<DataResponsive<Response.DashboardOverview>> GetDashboardOverview(Request.DashboardOverview requestData)
        {
            const string endpoint = "v1.0/GetDashboardOverview";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.DashboardOverview>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive<Response.DashboardSalesVelocity>> GetDashboardSalesVelocity(Request.DashboardSalesVelocity requestData)
        {
            const string endpoint = "v1.0/GetDashboardSalesVelocity";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.DashboardSalesVelocity>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive<Response.DashboardOccupancyHeatmap>> GetDashboardOccupancyHeatmap(Request.DashboardOccupancyHeatmap requestData)
        {
            const string endpoint = "v1.0/GetDashboardOccupancyHeatmap";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.DashboardOccupancyHeatmap>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive<Response.DashboardChannelDemographics>> GetDashboardChannelDemographics(Request.DashboardChannelDemographics requestData)
        {
            const string endpoint = "v1.0/GetDashboardChannelDemographics";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.DashboardChannelDemographics>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive<Response.DashboardFinanceRecon>> GetDashboardFinanceRecon(Request.DashboardFinanceRecon requestData)
        {
            const string endpoint = "v1.0/GetDashboardFinanceRecon";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.DashboardFinanceRecon>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }
    }
}
