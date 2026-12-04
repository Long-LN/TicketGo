using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.Admin.Models;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Lib.Utils;
using Lib.Utils.Extentions;

namespace APIClient.Ticket.Admin.ApiClient
{
    public class CategoryClient : ICategoryClient, IApiClient, IHttpClientConfigurable
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly string keyConfigURL = "APIClient:TicketAPIsAdmin";

        public CategoryClient(HttpClient httpClient, IConfiguration configuration)
        {
            _configuration = configuration;
            _httpClient = httpClient;
            var url = configuration.GetSection(keyConfigURL).Value;
            if (!string.IsNullOrEmpty(url))
            {
                _httpClient.BaseAddress = new System.Uri(url);
            }
        }

        public void Configure(HttpClient client, IConfiguration configuration)
        {
            var url = configuration.GetSection(keyConfigURL).Value;
            if (!string.IsNullOrEmpty(url))
            {
                client.BaseAddress = new System.Uri(url);
            }
        }

        public async Task<List<ClientResponse.TicketAPIsAdmin.CategoryDto>> GetListCategory()
        {
            var endpoint = "v1.0/GetListCategory";
            var responseData = await _httpClient.PostAsync<DataResponsive<List<ClientResponse.TicketAPIsAdmin.CategoryDto>>>(new { }, endpoint);
            return responseData?.Data ?? new List<ClientResponse.TicketAPIsAdmin.CategoryDto>();
        }
    }
}
