using Lib.Utils;
using Lib.Utils.Logging;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using NLog;
using NLog.Config;
using NLog.Targets;
using Xunit;

namespace Local.Tests;

[Collection("Local database configuration")]
public sealed class LocalLogRedactionTests : IDisposable
{
    private readonly IConfiguration previous = Config.configuration;

    public LocalLogRedactionTests()
    {
        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ticket:Local:Enabled"] = "true",
            ["Ticket:Local:AdminApiKey"] = "configured-private-api-marker"
        }).Build();
    }

    public void Dispose()
    {
        Config.configuration = previous;
    }

    [Theory]
    [InlineData("password")]
    [InlineData("passwordOld")]
    [InlineData("PasswordHash")]
    [InlineData("QRCodeHash")]
    [InlineData("p_QRCodeHash")]
    [InlineData("p_API_KEY")]
    [InlineData("Authorization")]
    [InlineData("connectionString")]
    [InlineData("X-Ticket-Cms-Actor")]
    public void ScalarSecretsAreHiddenBeforeSerialization(string name)
    {
        var result = LocalLogRedaction.SerializeParameter(name, "private-scalar-marker", new JsonSerializerSettings());
        Assert.DoesNotContain("private-scalar-marker", result);
        Assert.Contains("[REDACTED]", result);
    }

    [Fact]
    public void TicketQrInsideOrderJsonIsRedactedWithoutChangingPayload()
    {
        var payload = new { TicketsJSON = "[{\"TicketID\":7,\"QRCodeHash\":\"private-ticket-qr-marker\"}]" };
        var result = LocalLogRedaction.SerializeParameter("result", payload, new JsonSerializerSettings());
        Assert.DoesNotContain("private-ticket-qr-marker", result);
        Assert.Contains("[REDACTED]", result);
        Assert.Contains("private-ticket-qr-marker", payload.TicketsJSON);
    }

    [Fact]
    public void NestedFieldsAndJsonParameterValuesAreRedactedWithoutChangingTransport()
    {
        var nested = "{\"payload\":{\"Password\":\"nested-password-marker\",\"Username\":\"fixture-actor\"}}";
        var input = new
        {
            Actor = "fixture-actor",
            RequestID = "fixture-request",
            Parameters = new object[]
            {
                new { ParameterName = "p_json_input", Value = nested },
                new { ParameterName = "p_password", Value = "sql-password-marker" },
                new { Key = "Authorization", Value = "Bearer header-token-marker" }
            },
            Credentials = new { PasswordHash = "hash-marker" },
            ResponseCode = 1
        };
        var result = LocalLogRedaction.SerializeParameter("request", input, new JsonSerializerSettings());
        foreach (var secret in new[] { "nested-password-marker", "sql-password-marker", "header-token-marker", "hash-marker" })
        {
            Assert.DoesNotContain(secret, result);
        }
        Assert.Contains("fixture-actor", result);
        Assert.Contains("fixture-request", result);
        Assert.Contains("\"ResponseCode\":1", result);
        Assert.Contains("nested-password-marker", nested);
        Assert.Contains("sql-password-marker", JsonConvert.SerializeObject(input));
    }

    [Theory]
    [InlineData("[Input]: password: \"scalar-message-marker\"", "scalar-message-marker")]
    [InlineData("Login failed: Password='quoted value marker'; actor=fixture-actor", "quoted value marker")]
    [InlineData("Authorization: Bearer header-message-marker", "header-message-marker")]
    [InlineData("ConnectionString=\"Server=127.0.0.1;Password=connection-marker;\"", "connection-marker")]
    [InlineData("[Save] p_json_input: {\"Username\":\"fixture-actor\",\"Password\":\"json-message-marker\"}", "json-message-marker")]
    [InlineData("[Save] {\"payload\":{\"token\":\"unfinished-json-marker\"", "unfinished-json-marker")]
    public void PrefixedMessagesAndExceptionsDoNotRevealNamedSecrets(string message, string secret)
    {
        var result = LocalLogRedaction.Message(message);
        Assert.DoesNotContain(secret, result);
        Assert.Contains("[REDACTED]", result);
    }

    [Fact]
    public void PreservesDiagnosticFieldsAndMasksConfiguredKeyEvenWithoutFieldName()
    {
        var result = LocalLogRedaction.Message("[Save] {\"Actor\":\"fixture-actor\",\"RequestID\":\"request-1\",\"ResponseCode\":-3} key configured-private-api-marker");
        Assert.Contains("fixture-actor", result);
        Assert.Contains("request-1", result);
        Assert.Contains("\"ResponseCode\":-3", result);
        Assert.DoesNotContain("configured-private-api-marker", result);
    }

    [Fact]
    public void LoggerFileAndConsoleBoundariesBothApplyRedaction()
    {
        var oldLogging = LogManager.Configuration;
        var oldConsole = Console.Out;
        using var output = new StringWriter();
        var target = new MemoryTarget { Layout = "${message}" };
        var logging = new LoggingConfiguration();
        logging.AddRule(LogLevel.Trace, LogLevel.Fatal, target);
        try
        {
            LogManager.Configuration = logging;
            Console.SetOut(output);
            NLogLogger.Info("actor=fixture-actor password=info-marker");
            NLogLogger.TraceMessage("token=trace-marker");
            NLogLogger.LogWarning("api_key=warning-marker");
            NLogLogger.Fatal("password=fatal-marker");
            NLogLogger.PublishException(new InvalidOperationException("password=exception-marker"));
            var combined = output + string.Join("\n", target.Logs);
            foreach (var secret in new[] { "info-marker", "trace-marker", "warning-marker", "fatal-marker", "exception-marker" })
            {
                Assert.DoesNotContain(secret, combined);
            }
            Assert.Contains("fixture-actor", combined);
            Assert.True(target.Logs.Count >= 5);
        }
        finally
        {
            Console.SetOut(oldConsole);
            LogManager.Configuration = oldLogging;
        }
    }

    [Fact]
    public void RemoteModeRetainsExistingLoggingRepresentation()
    {
        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ticket:Local:Enabled"] = "false"
        }).Build();
        const string message = "[Input]: password: \"remote-test-marker\"";
        Assert.Equal(message, LocalLogRedaction.Message(message));
        var value = new { Password = "remote-test-marker", Actor = "fixture-actor" };
        var settings = new JsonSerializerSettings();
        Assert.Equal(JsonConvert.SerializeObject(value, settings), LocalLogRedaction.SerializeParameter("request", value, settings));
    }
}
