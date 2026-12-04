using System.Data.Common;
using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using MySQLHelpers;
using Xunit;

namespace Local.Tests;

[CollectionDefinition("Local database configuration", DisableParallelization = true)]
public sealed class LocalDatabaseCollection
{
}

[Collection("Local database configuration")]
public sealed class DatabaseGuardTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothStacksRejectARemoteDatabaseFileBeforeBuildingTheHost(bool publicStack)
    {
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, """{"Ticket":{"Local":{"Database":{"Host":"remote.invalid","Port":33407,"Username":"ticket_app","Password":"fixture"}}}}""");
            var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = Environments.Development });
            builder.Configuration["Ticket:Local:Enabled"] = "true";
            builder.Configuration["Ticket:Local:DatabaseConfigPath"] = file;
            Assert.Throws<InvalidOperationException>(() =>
            {
                if (publicStack)
                {
                    Microsoft.Extensions.Hosting.LocalDevelopmentExtensions.AddLocalDevelopment(builder);
                }
                else
                {
                    AspireApp.ServiceDefaults.LocalDevelopmentExtensions.AddLocalDevelopment(builder);
                }
            });
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ALocalSettingsFileCannotDisableTheLocalModeGuard(bool publicStack)
    {
        var file = Path.GetTempFileName();
        var previous = Environment.GetEnvironmentVariable("Ticket__Local__Enabled");
        try
        {
            File.WriteAllText(file, """{"Ticket":{"Local":{"Enabled":false,"Database":{"Host":"127.0.0.1","Port":33407,"Username":"ticket_app","Password":"fixture"}}}}""");
            var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = Environments.Development });
            builder.Configuration["Ticket:Local:Enabled"] = "true";
            builder.Configuration["Ticket:Local:DatabaseConfigPath"] = file;
            if (publicStack)
            {
                Microsoft.Extensions.Hosting.LocalDevelopmentExtensions.AddLocalDevelopment(builder);
            }
            else
            {
                AspireApp.ServiceDefaults.LocalDevelopmentExtensions.AddLocalDevelopment(builder);
            }
            Assert.True(builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"));
            Assert.Equal("true", Environment.GetEnvironmentVariable("Ticket__Local__Enabled"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("Ticket__Local__Enabled", previous);
            File.Delete(file);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothStacksAcceptLegacySettingsAndKeepNewValuesWhenBothArePresent(bool publicStack)
    {
        var file = Path.GetTempFileName();
        var previous = Environment.GetEnvironmentVariable("Ticket__Local__Enabled");
        try
        {
            File.WriteAllText(file, """{"Ticket":{"Local":{"Database":{"Host":"127.0.0.1","Port":33407,"Username":"ticket_app","Password":"fixture"}}}}""");
            var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = Environments.Development });
            builder.Configuration["Ticket:Local:Enabled"] = "true";
            builder.Configuration["Ticket:Local:DatabaseConfigPath"] = file;
            builder.Configuration["Ticket:Local:GateEnabled"] = "false";
            builder.Configuration["Ticket:Local:GateEnabled"] = "true";
            builder.Configuration["APIClient:TicketHomePage"] = "http://127.0.0.1:5614";

            AddLocalDevelopment(builder, publicStack);

            Assert.True(builder.Configuration.GetValue<bool>("Ticket:Local:Enabled"));
            Assert.True(builder.Configuration.GetValue<bool>("Ticket:Local:GateEnabled"));
            Assert.Equal("127.0.0.1", builder.Configuration["Ticket:Local:Database:Host"]);
            Assert.Equal("http://127.0.0.1:5614", builder.Configuration["APIClient:TicketHomePage"]);
        }
        finally
        {
            Environment.SetEnvironmentVariable("Ticket__Local__Enabled", previous);
            File.Delete(file);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothStacksRejectConflictingLocalFlags(bool publicStack)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = Environments.Development });
        builder.Configuration["Ticket:Local:Enabled"] = "false";
        builder.Configuration["Ticket:Local:Enabled"] = "true";

        var error = Assert.Throws<InvalidOperationException>(() => AddLocalDevelopment(builder, publicStack));
        Assert.Contains("Conflicting local-mode", error.Message);
    }

    private static void AddLocalDevelopment(HostApplicationBuilder builder, bool publicStack)
    {
        if (publicStack)
        {
            Microsoft.Extensions.Hosting.LocalDevelopmentExtensions.AddLocalDevelopment(builder);
        }
        else
        {
            AspireApp.ServiceDefaults.LocalDevelopmentExtensions.AddLocalDevelopment(builder);
        }
    }

    private static IConfiguration Configuration(string host = "127.0.0.1", string port = "33407", string? password = "local-test-only")
    {
        return new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ticket:Local:Enabled"] = "true",
            ["Ticket:Local:Database:Host"] = host,
            ["Ticket:Local:Database:Port"] = port,
            ["Ticket:Local:Database:Username"] = "ticket_app",
            ["Ticket:Local:Database:Password"] = password,
            ["ConnectionStrings:Ticket"] = "legacy-remote-value-must-never-be-used"
        }).Build();
    }

    [Theory]
    [InlineData("Ticket", "ticket_local")]
    [InlineData("CMS_Admin", "cms_admin_local")]
    public void LocalAliasesIgnoreInheritedRemoteConnectionStrings(string alias, string expectedSchema)
    {
        var connection = new DbConnectionStringBuilder { ConnectionString = LocalDatabaseConfiguration.Resolve(Configuration(), alias) };
        Assert.Equal("127.0.0.1", connection["Server"]);
        Assert.Equal(expectedSchema, connection["Database"]);
    }

    [Theory]
    [InlineData("remote.invalid", "33407")]
    [InlineData("127.0.0.1,remote.invalid", "33407")]
    [InlineData("localhost", "33407")]
    [InlineData("127.0.0.1", "3306")]
    public void ResolverRejectsAHostOrPortOutsideTheDedicatedLocalInstance(string host, string port)
    {
        Assert.Throws<InvalidOperationException>(() => LocalDatabaseConfiguration.Resolve(Configuration(host, port), "Ticket"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingLocalSecretDoesNotFallBackToInheritedCredentials(string? password)
    {
        Assert.Throws<InvalidOperationException>(() => LocalDatabaseConfiguration.Resolve(Configuration(password: password), "Ticket"));
    }

    [Fact]
    public void UnknownDatabaseAliasesAreDisabledInLocalMode()
    {
        Assert.Throws<InvalidOperationException>(() => LocalDatabaseConfiguration.Resolve(Configuration(), "1400_TrangChu"));
    }

    [Fact]
    public void ConnectionStringEntryPointNeverDecryptsLegacyConfigInLocalMode()
    {
        var previous = Config.configuration;
        try
        {
            Config.configuration = Configuration();
            var connection = Lib.Utils.ConnectionString.ResolveLocal("Ticket");
            Assert.Contains("ticket_local", connection);
            Assert.DoesNotContain("legacy-remote-value", connection);
        }
        finally
        {
            Config.configuration = previous;
        }
    }

    [Theory]
    [InlineData("Server=remote.invalid;Port=33407;Database=ticket_local;User ID=ticket_app;Password=fixture")]
    [InlineData("Server=127.0.0.1,remote.invalid;Port=33407;Database=ticket_local;User ID=ticket_app;Password=fixture")]
    [InlineData("Server=127.0.0.1;Port=3306;Database=ticket_local;User ID=ticket_app;Password=fixture")]
    [InlineData("Server=127.0.0.1;Port=33407;Database=production;User ID=ticket_app;Password=fixture")]
    [InlineData("Server=127.0.0.1;Port=33407;Database=ticket_local;User ID=root;Password=fixture")]
    public void MySqlHelperRejectsUnsafeSettingsBeforeItCanOpenTransport(string connection)
    {
        var previous = Environment.GetEnvironmentVariable("Ticket__Local__Enabled");
        try
        {
            Environment.SetEnvironmentVariable("Ticket__Local__Enabled", "true");
            Assert.Throws<InvalidOperationException>(() => new MySQLHelper(connection));
        }
        finally
        {
            Environment.SetEnvironmentVariable("Ticket__Local__Enabled", previous);
        }
    }

    [Fact]
    public void AHelperCreatedBeforeLocalModeCannotRetainARemoteConnection()
    {
        var previous = Environment.GetEnvironmentVariable("Ticket__Local__Enabled");
        try
        {
            Environment.SetEnvironmentVariable("Ticket__Local__Enabled", null);
            var helper = new MySQLHelper("Server=remote.invalid;Database=legacy");
            Environment.SetEnvironmentVariable("Ticket__Local__Enabled", "true");
            Assert.Throws<InvalidOperationException>(() => helper.Open());
        }
        finally
        {
            Environment.SetEnvironmentVariable("Ticket__Local__Enabled", previous);
        }
    }
}
