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
        private readonly string keyConfigURL = "APIsClient:LibAPIs";
        private readonly HttpClient httpClient;
        private readonly IConfiguration configuration;

        public SecurityClient(HttpClient httpClient, IConfiguration configuration)
        {
            this.httpClient = httpClient;
            this.configuration = configuration;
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
            client.BaseAddress = new Uri("http://127.0.0.1:5699/");
        }

        public async Task<string> EncryptPassword(ClientRequest.LibraryAPIs.EncryptPassword requestData)
        {
            if (configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                // The legacy catch below falls back to the input password. Never allow that in local mode.
                throw new InvalidOperationException("Password encryption requires Library API, which is disabled in local mode.");
            }
            var encryptPassURL = $"security?s={requestData.ServiceName}&u={requestData.UserName}&p={requestData.Password}";
            NLogLogger.Info($"encryptPassURL : {encryptPassURL}");
            try 
            {
                var encryptPassRes = await httpClient.GetStringAsync(encryptPassURL);
                NLogLogger.Info($"encryptPassRes : {encryptPassRes}");
                if (string.IsNullOrEmpty(encryptPassRes)) 
                {
                    return requestData.Password;
                }
                return encryptPassRes;
            }
            catch (Exception ex)
            {
                NLogLogger.Info($"encryptPassRes Error: {ex.Message}");
                return requestData.Password;
            }
        }
    }
}
