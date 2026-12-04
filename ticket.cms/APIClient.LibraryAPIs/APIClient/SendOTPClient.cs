using APIClient.LibraryAPIs.IAPIClient;
using APIClient.LibraryAPIs.Models;
using Lib.Utils;
using Lib.Utils.Attributes;
using Lib.Utils.Extentions;
using Microsoft.Extensions.Configuration;

namespace APIClient.LibraryAPIs.APIClient
{
    public class SendOTPClient : ISendOTPClient, IApiClient, IHttpClientConfigurable
    {
        private const string MailAuthorizationToken = "Bearer jfkdlajfkldsa89043242JK";
        private readonly HttpClient httpClient;

        public SendOTPClient(HttpClient httpClient, IConfiguration configuration)
        {
            this.httpClient = httpClient;
        }

        public void Configure(HttpClient client, IConfiguration configuration)
        {
        }

        [LogParameter]
        public async Task<ClientResponse.LibraryAPIs.SendMailResponse> SendEmail(ClientRequest.LibraryAPIs.SendEmail requestData)
        {
            var raw = new
            {
                template_name = requestData.template_name,
                toEmail = requestData.toEmail,
                fromEmail = "ticket",
                manualSubject = requestData.manualSubject,
                variables = requestData.variables
            };

            var headers = new Dictionary<string, string>
            {
                { "Authorization", MailAuthorizationToken }
            };

            return await httpClient.PostAsync<ClientResponse.LibraryAPIs.SendMailResponse>(
                raw,
                $"{Config.GetAppsetting("ServiceSendEmail")}sendEmail",
                headers);
        }
    }
}
