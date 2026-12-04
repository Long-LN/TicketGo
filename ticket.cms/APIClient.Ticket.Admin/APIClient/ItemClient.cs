using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.Admin.Models;
using Lib.Utils;
using Lib.Utils.Extentions;
using Microsoft.Extensions.Configuration;
using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace APIClient.Ticket.Admin.APIClient
{
    public class ItemClient : IItemClient, IApiClient, IHttpClientConfigurable
    {
        private readonly string keyConfigURL = "APIClient:TicketAPIsAdmin";
        private readonly HttpClient httpClient;

        public ItemClient(HttpClient httpClient)
        {
            this.httpClient = httpClient;
        }

        public void Configure(HttpClient client, IConfiguration configuration)
        {
            var url = configuration.GetSection(keyConfigURL).Value;
            if (string.IsNullOrEmpty(url)) throw new InvalidOperationException($"{keyConfigURL}: URL is not configured.");
            client.BaseAddress = new Uri(url);
        }

        private async Task<T> PostAsync<T>(object requestData, string endpoint)
        {
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<T>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ItemGetListAll>> GetItemListAll(ClientRequest.TicketAPIsAdmin.ItemGetListAll requestData)
        {
            var response = await PostAsync<DataResponsive<ClientResponse.TicketAPIsAdmin.ItemGetListAll>>(requestData, "v1.0/GetItemListAll");
            return response;
        }
    }
}
