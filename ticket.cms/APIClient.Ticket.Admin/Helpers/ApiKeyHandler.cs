using Lib.Utils;
using Microsoft.Extensions.Configuration;

namespace APIClient.Ticket.Admin.Helpers;

public sealed class ApiKeyHandler : DelegatingHandler
{
    private readonly IConfiguration configuration;

    public ApiKeyHandler(IConfiguration configuration)
    {
        this.configuration = configuration;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var apiKey = configuration["APIKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return base.SendAsync(request, cancellationToken);
        }
        request.Headers.Remove("X-API-KEY");
        request.Headers.Add("X-API-KEY", Config.GenerateAPIKey(apiKey));
        return base.SendAsync(request, cancellationToken);
    }
}
