using APIClient.Ticket.Admin.IAPIClient;
using Lib.Utils;
using Lib.Utils.Extentions;
using Microsoft.Extensions.Configuration;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace APIClient.Ticket.Admin.APIClient
{
    public class TicketClient : ITicketClient, IApiClient, IHttpClientConfigurable
    {
        private readonly string keyConfigURL = "APIClient:TicketAPIsAdmin";
        private readonly HttpClient httpClient;

        public TicketClient(HttpClient httpClient)
        {
            this.httpClient = httpClient;
        }

        public async Task<DataResponsive> RevokeTicketLocal(Request.TicketRevokeLocal requestData)
        {
            return await httpClient.PostAsync<DataResponsive>(requestData, "v1.0/RevokeTicketLocal");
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

        public async Task<DataResponsive<Response.TicketShowDropdown>> GetTicketShowDropdown(Request.TicketShowDropdown requestData)
        {
            const string endpoint = "v1.0/GetTicketShowDropdown";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive<Response.TicketShowDropdown>>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData;
        }

        public async Task<DataResponsive<Response.TicketScheduleDropdown>> GetTicketScheduleDropdown(Request.TicketScheduleDropdown requestData)
        {
            const string endpoint = "v1.0/GetTicketScheduleDropdown";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive<Response.TicketScheduleDropdown>>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData;
        }

        public async Task<DataResponsive<Response.TicketStatusOptions>> GetTicketStatusOptions(Request.TicketStatusOptions requestData)
        {
            const string endpoint = "v1.0/GetTicketStatusOptions";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive<Response.TicketStatusOptions>>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData;
        }

        public async Task<Response.TicketGetList> GetListTicket(Request.TicketGetList requestData)
        {
            const string endpoint = "v1.0/GetListTicket";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive<Response.TicketGetList>>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData?.Data;
        }

        public async Task<Response.TicketGetDetail> GetDetailTicket(Request.TicketGetDetail requestData)
        {
            const string endpoint = "v1.0/GetDetailTicket";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive<Response.TicketGetDetail>>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData?.Data;
        }

        public async Task<DataResponsive<Response.TicketCancel>> CancelTicket(Request.TicketCancel requestData)
        {
            const string endpoint = "v1.0/CancelTicket";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive<Response.TicketCancel>>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData;
        }

        public async Task<DataResponsive<Response.TicketRefundFailed>> RefundFailedTicket(Request.TicketRefundFailed requestData)
        {
            const string endpoint = "v1.0/RefundFailedTicket";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive<Response.TicketRefundFailed>>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData;
        }
    }
}
