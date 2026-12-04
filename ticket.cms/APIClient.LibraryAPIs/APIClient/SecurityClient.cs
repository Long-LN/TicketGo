using APIClient.LibraryAPIs.IAPIClient;
using APIClient.LibraryAPIs.Models;
using Lib.Utils;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace APIClient.LibraryAPIs.APIClient
{
    public class SecurityClient : ISecurityClient, IApiClient, IHttpClientConfigurable
    {
        private readonly string keyConfigURL = "APIClient:LibAPIs";
        private readonly HttpClient httpClient;

        public SecurityClient(HttpClient httpClient)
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
            client.BaseAddress = new Uri("http://127.0.0.1:5699/");
        }

        public async Task<string> EncryptPassword(ClientRequest.LibraryAPIs.EncryptPassword requestData)
        {
            var encryptPassURL = $"security?s={requestData.ServiceName}&u={requestData.UserName}&p={requestData.Password}";
            NLogLogger.Info($"encryptPassURL : {encryptPassURL}");
            var encryptPassRes = await httpClient.GetStringAsync(encryptPassURL);
            NLogLogger.Info($"encryptPassRes : {encryptPassRes}");
            return encryptPassRes;
        }
    }
}
