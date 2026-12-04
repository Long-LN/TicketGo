using System.Data.Common;
using System.Text.Json;
using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using MySQLHelpers;
using Xunit;

namespace Local.Tests;

[Collection("Local database configuration")]
public sealed class AcceptanceDatabaseTests : IDisposable
{
    private const string RunId = "0123456789abcdef0123456789abcdef";
    private const string Schema = "cms_banner_test_" + RunId;
    private readonly Dictionary<string, string?> previous = new();

    public AcceptanceDatabaseTests()
    {
        foreach (var key in new[] { "Ticket__Local__Enabled", "Ticket__Local__Acceptance__RunId", "Ticket__Local__Acceptance__Schema", "DOTNET_ENVIRONMENT", "ASPNETCORE_ENVIRONMENT" })
        {
            previous[key] = Environment.GetEnvironmentVariable(key);
        }
        Environment.SetEnvironmentVariable("Ticket__Local__Enabled", "true");
        Environment.SetEnvironmentVariable("Ticket__Local__Acceptance__RunId", RunId);
        Environment.SetEnvironmentVariable("Ticket__Local__Acceptance__Schema", Schema);
        Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", "Development");
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
    }

    public void Dispose()
    {
        foreach (var item in previous)
        {
            Environment.SetEnvironmentVariable(item.Key, item.Value);
        }
    }

    private static IConfigurationRoot Configuration()
    {
        return new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ticket:Local:Enabled"] = "true",
            ["Ticket:Local:Database:Host"] = "127.0.0.1",
            ["Ticket:Local:Database:Port"] = "33407",
            ["Ticket:Local:Database:Username"] = "ticket_app",
            ["Ticket:Local:Database:Password"] = "fixture-only",
            ["Ticket:Local:Acceptance:RunId"] = RunId,
            ["Ticket:Local:Acceptance:Schema"] = Schema
        }).Build();
    }

    [Fact]
    public void ExplicitAcceptanceUsesOnlyItsBusinessSchemaAndRetainsAdminAlias()
    {
        var configuration = Configuration();
        var business = LocalDatabaseConfiguration.Resolve(configuration, "Ticket");
        var admin = LocalDatabaseConfiguration.Resolve(configuration, "CMS_Admin");
        Assert.Equal(Schema, new DbConnectionStringBuilder { ConnectionString = business }["Database"]);
        Assert.Equal("cms_admin_local", new DbConnectionStringBuilder { ConnectionString = admin }["Database"]);
        LocalMySqlGuard.Validate(business);
        LocalMySqlGuard.Validate(admin);
        Assert.Throws<InvalidOperationException>(() => LocalMySqlGuard.Validate(business.Replace(Schema, "ticket_local")));
    }

    [Theory]
    [InlineData(null, Schema)]
    [InlineData(RunId, null)]
    [InlineData("", Schema)]
    [InlineData("not-a-uuid", Schema)]
    [InlineData("0123456789ABCDEF0123456789ABCDEF", Schema)]
    [InlineData(RunId, "ticket_local")]
    [InlineData(RunId, "cms_banner_test_ffffffffffffffffffffffffffffffff")]
    [InlineData(RunId, "cms_banner_test_0123456789abcdef0123456789abcdef_extra")]
    public void MismatchedOrIncompleteIdentityFailsBeforeTransport(string? runId, string? schema)
    {
        var configuration = Configuration();
        configuration["Ticket:Local:Acceptance:RunId"] = runId;
        configuration["Ticket:Local:Acceptance:Schema"] = schema;
        Environment.SetEnvironmentVariable("Ticket__Local__Acceptance__RunId", runId);
        Environment.SetEnvironmentVariable("Ticket__Local__Acceptance__Schema", schema);
        Assert.Throws<InvalidOperationException>(() => LocalDatabaseConfiguration.Resolve(configuration, "Ticket"));
        Assert.Throws<InvalidOperationException>(() => LocalMySqlGuard.Validate("Server=127.0.0.1;Port=33407;Database=" + Schema + ";User ID=ticket_app;Password=fixture"));
    }

    [Theory]
    [InlineData("Server", "remote.invalid")]
    [InlineData("Server", "localhost")]
    [InlineData("Port", "3306")]
    [InlineData("User ID", "root")]
    [InlineData("Connection Protocol", "NamedPipe")]
    [InlineData("Database", "production")]
    [InlineData("Database", "cms_banner_test_ffffffffffffffffffffffffffffffff")]
    public void AcceptanceNeverWeakensTheConnectionTargetGuard(string key, string value)
    {
        var connection = new DbConnectionStringBuilder { ConnectionString = LocalDatabaseConfiguration.Resolve(Configuration(), "Ticket") };
        connection[key] = value;
        Assert.Throws<InvalidOperationException>(() => LocalMySqlGuard.Validate(connection.ConnectionString));
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData(null)]
    public void AcceptanceCannotOpenOutsideDevelopment(string? environment)
    {
        Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", environment);
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", environment);
        Assert.Throws<InvalidOperationException>(() => LocalMySqlGuard.Validate(LocalDatabaseConfiguration.Resolve(Configuration(), "Ticket")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    public void DisabledLocalModeDoesNotActivateAnAcceptanceTarget(string? enabled)
    {
        var configuration = Configuration();
        configuration["Ticket:Local:Enabled"] = enabled;
        Assert.Throws<InvalidOperationException>(() => LocalDatabaseConfiguration.Resolve(configuration, "Ticket"));
    }

    [Fact]
    public void NoAcceptanceConfigurationKeepsTheOriginalTwoSchemaAllowlist()
    {
        var configuration = Configuration();
        configuration["Ticket:Local:Acceptance:RunId"] = null;
        configuration["Ticket:Local:Acceptance:Schema"] = null;
        Environment.SetEnvironmentVariable("Ticket__Local__Acceptance__RunId", null);
        Environment.SetEnvironmentVariable("Ticket__Local__Acceptance__Schema", null);
        var original = LocalDatabaseConfiguration.Resolve(configuration, "Ticket");
        Assert.Equal("ticket_local", new DbConnectionStringBuilder { ConnectionString = original }["Database"]);
        LocalMySqlGuard.Validate(original);
        Assert.Throws<InvalidOperationException>(() => LocalMySqlGuard.Validate(original.Replace("ticket_local", Schema)));
    }

    [Fact]
    public void StartupPassesOnlyTheValidatedFileIdentityToTheProcessGuard()
    {
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, JsonSerializer.Serialize(new
            {
                Ticket = new { Local = new { Database = new { Host = "127.0.0.1", Port = 33407, Username = "ticket_app", Password = "fixture" }, Acceptance = new { RunId, Schema } } }
            }));
            var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = Environments.Development });
            builder.Configuration["Ticket:Local:Enabled"] = "true";
            builder.Configuration["Ticket:Local:DatabaseConfigPath"] = file;
            AspireApp.ServiceDefaults.LocalDevelopmentExtensions.AddLocalDevelopment(builder);
            Assert.Equal(RunId, Environment.GetEnvironmentVariable("Ticket__Local__Acceptance__RunId"));
            Assert.Equal(Schema, Environment.GetEnvironmentVariable("Ticket__Local__Acceptance__Schema"));
            LocalMySqlGuard.Validate(LocalDatabaseConfiguration.Resolve(builder.Configuration, "Ticket"));
        }
        finally
        {
            File.Delete(file);
        }
    }
}
