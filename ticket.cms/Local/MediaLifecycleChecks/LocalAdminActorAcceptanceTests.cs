using System.Net;
using System.Security.Claims;
using APIClient.Ticket.Admin.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace MediaLifecycleChecks;

public sealed class LocalAdminActorAcceptanceTests
{
    [Theory]
    [InlineData(false, "http://localhost:5611/v1.0/GetBannerCategories", true)]
    [InlineData(false, "http://localhost:5521/v1.0/GetBannerCategories", false)]
    [InlineData(true, "http://localhost:5521/v1.0/GetBannerCategories", true)]
    [InlineData(true, "http://127.0.0.1:5521/v1.0/GetBannerCategories", true)]
    [InlineData(true, "http://localhost:5611/v1.0/GetBannerCategories", false)]
    [InlineData(true, "http://remote.invalid:5521/v1.0/GetBannerCategories", false)]
    [InlineData(true, "https://localhost:5521/v1.0/GetBannerCategories", false)]
    [InlineData(true, "http://localhost:5522/v1.0/GetBannerCategories", false)]
    public async Task AcceptanceSignsOnlyItsExplicitFixedPort(bool acceptance, string url, bool allowed)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ticket:Local:Enabled"] = "true",
            ["Ticket:Local:AdminApiKey"] = new string('a', 48),
            ["Ticket:Local:AdminActorSigningKey"] = new string('b', 48)
        }).Build();
        if (acceptance)
        {
            configuration["Ticket:Local:Acceptance:RunId"] = "0123456789abcdef0123456789abcdef";
            configuration["Ticket:Local:Acceptance:Schema"] = "cms_banner_test_0123456789abcdef0123456789abcdef";
        }
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("UserData", "{\"UserID\":777,\"Username\":\"owned.fixture\"}") }, "fixture"))
        };
        var transport = new RecordingTransport();
        using var client = new HttpClient(new LocalAdminActorHandler(configuration, new HttpContextAccessor { HttpContext = context }) { InnerHandler = transport });
        if (allowed)
        {
            using var response = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(transport.Signed);
        }
        else
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => client.GetAsync(url));
            Assert.False(transport.Called);
        }
    }

    private sealed class RecordingTransport : HttpMessageHandler
    {
        public bool Called { get; private set; }
        public bool Signed { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Called = true;
            Signed = request.Headers.Contains("X-API-KEY") && request.Headers.Contains("X-Ticket-Cms-Actor");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
