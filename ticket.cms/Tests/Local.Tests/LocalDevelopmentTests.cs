using System.Net;
using LocalOnlyHttpHandler = AspireApp.ServiceDefaults.LocalOnlyHttpHandler;
using Lib.Redis;
using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Local.Tests;

[Collection("Local database configuration")]
public class LocalDevelopmentTests
{
    [Theory]
    [InlineData("https://localhost/payment")]
    [InlineData("http://117.103.207.42/security")]
    [InlineData("http://integrations.invalid/library/")]
    public async Task ExternalIntegrationsCannotReachTransportInLocalMode(string url)
    {
        var transport = new RecordingTransport();
        using var client = new HttpClient(new LocalOnlyHttpHandler { InnerHandler = transport });
        var result = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, result.StatusCode);
        Assert.Contains("local_integration_disabled", await result.Content.ReadAsStringAsync());
        Assert.False(transport.Called);
    }

    [Theory]
    [InlineData("http://localhost:5612/v1.0/UploadObject")]
    [InlineData("http://127.0.0.1:5614/apis-home/")]
    [InlineData("http://[::1]:5615/seatselectionhub")]
    public async Task LocalServiceRequestsReachTransport(string url)
    {
        var transport = new RecordingTransport();
        using var client = new HttpClient(new LocalOnlyHttpHandler { InnerHandler = transport });
        var result = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.True(transport.Called);
    }

    [Fact]
    public void LocalRedisIgnoresInheritedRemoteSentinelSettings()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ticket:Local:Enabled"] = "true",
            ["Ticket:Local:Redis"] = "127.0.0.1:6480",
            ["RedisConnectionPoolOptions:UseSentinel"] = "true",
            ["RedisConnectionPoolOptions:SentinelHosts:0"] = "remote.invalid:26379"
        }).Build();
        var options = RedisServiceExtensions.GetConnectionOptions(configuration);
        Assert.False(options.UseSentinel);
        Assert.Empty(options.SentinelHosts);
        Assert.Equal("127.0.0.1:6480", options.ConnectionString);
    }

    [Fact]
    public void LocalRedisRejectsRemoteConfiguration()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ticket:Local:Enabled"] = "true",
            ["Ticket:Local:Redis"] = "remote.invalid:6379"
        }).Build();
        Assert.Throws<InvalidOperationException>(() => RedisServiceExtensions.GetConnectionOptions(configuration));
    }

    [Fact]
    public void ProductionCannotEnableLocalMode()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = Environments.Production });
        builder.Configuration["Ticket:Local:Enabled"] = "true";
        Assert.Throws<InvalidOperationException>(() => AspireApp.ServiceDefaults.LocalDevelopmentExtensions.AddLocalDevelopment(builder));
    }

    [Fact]
    public async Task PublicStackAlsoBlocksRemoteTransport()
    {
        var transport = new RecordingTransport();
        using var client = new HttpClient(new Microsoft.Extensions.Hosting.LocalOnlyHttpHandler { InnerHandler = transport });
        var response = await client.GetAsync("https://remote.invalid/");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.False(transport.Called);
    }

    [Theory]
    [InlineData(true, "http://localhost:9100/ticket-local/Ticket/", "http://localhost:9100/ticket-local/Ticket/Banner/image.png", true)]
    [InlineData(false, "http://localhost:9100/ticket-local/Ticket/", "http://localhost:9100/ticket-local/Ticket/Banner/image.png", false)]
    [InlineData(true, "http://remote.invalid/media/", "http://remote.invalid/media/Banner/image.png", false)]
    [InlineData(true, "http://localhost:9100/media/", "http://localhost:9001/media/Banner/image.png", false)]
    [InlineData(true, "http://localhost:9100/media/", "http://localhost:9100/media/Banner/../image.png", false)]
    [InlineData(false, "https://media.example/media/", "https://media.example/media/Banner/image.png", true)]
    public void LocalMediaOnlyAllowsHttpForConfiguredLoopback(bool localMode, string root, string value, bool expected)
    {
        var previous = Config.configuration;
        try
        {
            Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Ticket:Local:Enabled"] = localMode.ToString()
            }).Build();
            Assert.Equal(expected, ContentSecurity.TryGetMediaPath(value, root, out _));
        }
        finally
        {
            Config.configuration = previous;
        }
    }

    private sealed class RecordingTransport : HttpMessageHandler
    {
        public bool Called { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Called = true;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
