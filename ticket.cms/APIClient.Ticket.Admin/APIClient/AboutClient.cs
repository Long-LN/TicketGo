using APIClient.Ticket.Admin.IAPIClient;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Microsoft.Extensions.Configuration;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace APIClient.Ticket.Admin.APIClient
{
    public class AboutClient : IAboutClient, IApiClient, IHttpClientConfigurable
    {
        private const string KeyConfigUrl = "APIClient:TicketAPIsAdmin";

        private readonly HttpClient httpClient;

        public AboutClient(HttpClient httpClient)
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

        public async Task<Response.AboutGet?> GetAbout()
        {
            const string endpoint = "v1.0/GetAbout";
            var responseData = await httpClient.PostAsync<DataResponsive<Response.AboutGet>>(new { }, endpoint);
            NLogLogger.Info($"GetAbout ResponseCode={responseData?.ResponseCode}");
            if (responseData?.ResponseCode == EResponseCode.DATA_NOT_FOUND.Id)
            {
                return responseData.Data ?? new Response.AboutGet();
            }
            return responseData?.ResponseCode == EResponseCode.SUCCESS.Id ? responseData.Data : null;
        }

        public async Task<DataResponsive> UpdateAbout(Request.AboutUpdate requestData)
        {
            const string endpoint = "v1.0/UpdateAbout";
            NLogLogger.Info("UpdateAbout request");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }
    }
}
