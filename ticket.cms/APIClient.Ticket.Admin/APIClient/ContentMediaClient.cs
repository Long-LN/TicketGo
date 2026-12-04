using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.Admin.Models.RequestData;
using Lib.Utils;
using Lib.Utils.Extentions;
using Microsoft.Extensions.Configuration;

namespace APIClient.Ticket.Admin.APIClient;

public sealed class ContentMediaClient : IContentMediaClient, IApiClient, IHttpClientConfigurable
{
    private readonly HttpClient httpClient;

    public ContentMediaClient(HttpClient httpClient, IConfiguration configuration)
    {
        this.httpClient = httpClient;
        Configure(httpClient, configuration);
    }

    public void Configure(HttpClient client, IConfiguration configuration)
    {
        var url = configuration["APIClient:TicketAPIsAdmin"];
        if (string.IsNullOrEmpty(url))
        {
            throw new InvalidOperationException("APIClient:TicketAPIsAdmin: URL is not configured.");
        }
        client.BaseAddress = new Uri(url);
    }

    public Task<DataResponsive> Register(ContentMediaRequestData request)
    {
        return httpClient.PostAsync<DataResponsive>(request, "v1.0/ContentMedia_Register");
    }

    public Task<DataResponsive> Discard(ContentMediaRequestData request)
    {
        return httpClient.PostAsync<DataResponsive>(request, "v1.0/ContentMedia_Discard");
    }
}
