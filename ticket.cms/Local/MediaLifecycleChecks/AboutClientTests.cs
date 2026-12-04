using System.Net;
using System.Text;
using APIClient.Ticket.Admin.APIClient;
using Lib.Utils.Enum;
using Xunit;

namespace MediaLifecycleChecks;

public sealed class AboutClientTests
{
    private sealed class Handler(string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("/v1.0/GetAbout", request.RequestUri!.AbsolutePath);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        }
    }

    [Fact]
    public async Task SuccessRetainsTheSingleton()
    {
        using var http = new HttpClient(new Handler("{\"ResponseCode\":1,\"Data\":{\"AboutInfo\":{\"ContentID\":1,\"ContentHTML\":\"<p>fixture</p>\"}}}")) { BaseAddress = new Uri("http://localhost/") };
        var result = await new AboutClient(http).GetAbout();
        Assert.Equal(1, result!.AboutInfo!.ContentID);
    }

    [Fact]
    public async Task BusinessFailureWithStaleDataDoesNotOpenWritableForm()
    {
        using var http = new HttpClient(new Handler("{\"ResponseCode\":-99,\"Data\":{\"AboutInfo\":{\"ContentID\":1}}}")) { BaseAddress = new Uri("http://localhost/") };
        Assert.Null(await new AboutClient(http).GetAbout());
    }

    [Fact]
    public async Task NotFoundAllowsFirstSaveWithoutTreatingTransportFailureAsEmpty()
    {
        using var http = new HttpClient(new Handler("{\"ResponseCode\":" + EResponseCode.DATA_NOT_FOUND.Id + ",\"Data\":null}")) { BaseAddress = new Uri("http://localhost/") };
        var result = await new AboutClient(http).GetAbout();
        Assert.NotNull(result);
        Assert.Null(result.AboutInfo);
    }
}
