using Lib.Utils.InternalAuth;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace APIClient.Ticket.Admin.Helpers;

// IHttpContextAccessor reads the current request, including when HttpClient pools handlers.
public sealed class LocalAdminActorHandler(IConfiguration configuration, IHttpContextAccessor accessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var uri = request.RequestUri;
        var adminPort = 5611;
        var acceptanceRunId = configuration["Ticket:Local:Acceptance:RunId"];
        var acceptanceSchema = configuration["Ticket:Local:Acceptance:Schema"];
        if (acceptanceRunId != null || acceptanceSchema != null)
        {
            if (!Guid.TryParseExact(acceptanceRunId, "N", out var runId) || acceptanceRunId != runId.ToString("N")
                || acceptanceSchema != "cms_banner_test_" + acceptanceRunId)
            {
                throw new InvalidOperationException("Invalid local acceptance database identity.");
            }
            adminPort = 5521;
        }
        if (uri == null || uri.Scheme != "http" || !uri.IsLoopback || uri.Port != adminPort)
        {
            throw new InvalidOperationException("Local Admin API calls require the fixed loopback endpoint.");
        }
        var principal = accessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true)
        {
            throw new InvalidOperationException("Local Admin API calls require an authenticated CMS actor.");
        }
        var claim = principal.FindFirst("UserData")?.Value;
        if (string.IsNullOrWhiteSpace(claim))
        {
            throw new InvalidOperationException("The CMS actor identity is missing.");
        }
        using var identity = JsonDocument.Parse(claim);
        var userId = identity.RootElement.GetProperty("UserID").GetInt32();
        var username = identity.RootElement.GetProperty("Username").GetString();
        var key = configuration["Ticket:Local:AdminApiKey"];
        var signingKey = configuration["Ticket:Local:AdminActorSigningKey"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < 32 || string.IsNullOrWhiteSpace(signingKey))
        {
            throw new InvalidOperationException("Local Admin API authentication is not configured.");
        }
        var action = request.Method.Method + ":" + uri.AbsolutePath;
        request.Headers.Remove("X-API-KEY");
        request.Headers.Remove(CmsActorAssertion.HeaderName);
        request.Headers.Add("X-API-KEY", key);
        request.Headers.Add(CmsActorAssertion.HeaderName,
            CmsActorAssertion.Create(signingKey, userId, username ?? string.Empty, action, DateTimeOffset.UtcNow));
        return base.SendAsync(request, cancellationToken);
    }
}
