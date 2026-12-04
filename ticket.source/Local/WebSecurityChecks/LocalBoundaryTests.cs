using System.Net;
using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using MySQLHelpers;
using Xunit;

namespace WebSecurityChecks;

public class LocalBoundaryTests
{
    [Theory]
    [InlineData("https://integrations.invalid/service")]
    [InlineData("http://192.0.2.1/service")]
    public async Task Remote_http_is_blocked_before_transport(string uri)
    {
        var transport = new MemoryTransport();
        using var handler = new LocalOnlyHttpHandler { InnerHandler = transport };
        using var client = new HttpMessageInvoker(handler);
        using var response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, uri), CancellationToken.None);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(0, transport.Calls);
    }

    [Theory]
    [InlineData("http://localhost:5614/read")]
    [InlineData("http://127.0.0.1:5614/read")]
    [InlineData("http://[::1]:5614/read")]
    public async Task Loopback_http_uses_only_the_supplied_memory_transport(string uri)
    {
        var transport = new MemoryTransport();
        using var handler = new LocalOnlyHttpHandler { InnerHandler = transport };
        using var client = new HttpMessageInvoker(handler);
        using var response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, uri), CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, transport.Calls);
    }

    [Fact]
    public void Local_mode_is_rejected_in_production_before_loading_private_config()
    {
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true, EnvironmentName = Environments.Production });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = "true" });

        Assert.Throws<InvalidOperationException>(() => builder.AddLocalDevelopment());
    }

    [Theory]
    [InlineData("CMS_Admin", "cms_admin_local")]
    [InlineData("Ticket", "ticket_local")]
    public void Resolver_keeps_workspace_target_and_ignores_remote_fallback(string alias, string schema)
    {
        var configuration = DatabaseConfiguration();
        configuration["ConnectionStrings:" + alias] = "synthetic-remote-fallback";

        var resolved = new MySqlConnector.MySqlConnectionStringBuilder(LocalDatabaseConfiguration.Resolve(configuration, alias));

        Assert.Equal("127.0.0.1", resolved.Server);
        Assert.Equal(33407u, resolved.Port);
        Assert.Equal(schema, resolved.Database);
        Assert.Equal("ticket_app", resolved.UserID);
    }

    [Theory]
    [InlineData("Host", "192.0.2.1")]
    [InlineData("Port", "3306")]
    [InlineData("Username", "root")]
    [InlineData("Password", "")]
    public void Resolver_rejects_missing_or_nonworkspace_settings(string field, string value)
    {
        var configuration = DatabaseConfiguration();
        configuration["Ticket:Local:Database:" + field] = value;

        Assert.Throws<InvalidOperationException>(() => LocalDatabaseConfiguration.Resolve(configuration, "Ticket"));
    }

    [Fact]
    public void Resolver_rejects_unknown_database_alias()
    {
        Assert.Throws<InvalidOperationException>(() => LocalDatabaseConfiguration.Resolve(DatabaseConfiguration(), "Unknown"));
    }

    [Theory]
    [InlineData("192.0.2.1", 33407, "ticket_local", "ticket_app")]
    [InlineData("127.0.0.1", 3306, "ticket_local", "ticket_app")]
    [InlineData("127.0.0.1", 33407, "other_schema", "ticket_app")]
    [InlineData("127.0.0.1", 33407, "ticket_local", "root")]
    public void Database_guard_rejects_nonworkspace_target_before_transport(string host, uint port, string schema, string user)
    {
        var previous = Environment.GetEnvironmentVariable("Ticket__Local__Enabled");
        try
        {
            Environment.SetEnvironmentVariable("Ticket__Local__Enabled", "true");
            var candidate = new MySqlConnector.MySqlConnectionStringBuilder { Server = host, Port = port, Database = schema, UserID = user, Password = "synthetic-test-password" };

            Assert.Throws<InvalidOperationException>(() => LocalMySqlGuard.Validate(candidate.ConnectionString));
        }
        finally
        {
            Environment.SetEnvironmentVariable("Ticket__Local__Enabled", previous);
        }
    }

    private static IConfigurationRoot DatabaseConfiguration()
    {
        return new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ticket:Local:Database:Host"] = "127.0.0.1",
            ["Ticket:Local:Database:Port"] = "33407",
            ["Ticket:Local:Database:Username"] = "ticket_app",
            ["Ticket:Local:Database:Password"] = "synthetic-test-password"
        }).Build();
    }

    private sealed class MemoryTransport : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
