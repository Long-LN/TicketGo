using APIClient.Ticket.Admin.IAPIClient;
using Lib.Utils;
using Lib.Utils.Extentions;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Text;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace APIClient.Ticket.Admin.APIClient
{
    public class LocationClient : ILocationClient, IApiClient, IHttpClientConfigurable
    {
        private readonly string keyConfigURL = "APIClient:TicketAPIsAdmin";
        private readonly HttpClient httpClient;

        public LocationClient(HttpClient httpClient, IConfiguration configuration)
        {
            this.httpClient = httpClient;
            var url = configuration.GetSection(keyConfigURL).Value;
            if (string.IsNullOrEmpty(url))
            {
                throw new InvalidOperationException($"{keyConfigURL}: URL is not configured.");
            }
            this.httpClient.BaseAddress = new Uri(url);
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

        public async Task<Response.LocationGetCountry> Location_GetCountries()
        {
            var endpoint = "v1.0/Location_GetCountries";
            var responseData = await httpClient.PostAsync<DataResponsive<Response.LocationGetCountry>>("", endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }

        public async Task<Response.LocationGetProvince> Location_GetProvinces(Request.LocationGetProvince requestData)
        {
            var endpoint = "v1.0/Location_GetProvinces";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.LocationGetProvince>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }

        public async Task<Response.LocationGetWard> Location_GetWards(Request.LocationGetWard requestData)
        {
            var endpoint = "v1.0/Location_GetWards";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.LocationGetWard>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }
    }
}
