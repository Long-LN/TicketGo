using System.Globalization;
using System.Net.Http.Json;
using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Microsoft.Extensions.Configuration;

namespace APIClient.TicketAPIs.HomePage.APIClient
{
    public sealed class RecruitmentClient(HttpClient httpClient) : IRecruitmentClient, IApiClient, IHttpClientConfigurable
    {
        public void Configure(HttpClient client, IConfiguration configuration)
        {
            var url = configuration["APIClient:TicketHomePage"];
            if (!Uri.TryCreate(url, UriKind.Absolute, out var baseAddress))
            {
                throw new InvalidOperationException("APIClient:TicketHomePage is not configured.");
            }
            client.BaseAddress = new Uri(baseAddress.AbsoluteUri.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(60);
        }

        public async Task<DataResponsive<CareerApplicationResponse>> SubmitApplicationAsync(CareerApplicationRequest request, CancellationToken cancellationToken)
        {
            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(request.ArticleID.ToString(CultureInfo.InvariantCulture)), "ArticleID");
            content.Add(new StringContent(request.FullName), "FullName");
            content.Add(new StringContent(request.PhoneNumber), "PhoneNumber");
            content.Add(new StringContent(request.Email), "Email");
            content.Add(new StreamContent(request.CvFile.OpenReadStream()), "CvFile", "cv" + Path.GetExtension(request.CvFile.FileName).ToLowerInvariant());
            using var message = new HttpRequestMessage(HttpMethod.Post, "v1.0/SubmitCareerApplication") { Content = content };
            if (System.Net.IPAddress.TryParse(request.IpAddress, out var applicantIp))
            {
                message.Headers.Add("X-Forwarded-For", applicantIp.ToString());
            }
            using var response = await httpClient.SendAsync(message, cancellationToken);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<DataResponsive<CareerApplicationResponse>>(cancellationToken)
                ?? throw new InvalidDataException("Empty recruitment response.");
        }
    }
}
