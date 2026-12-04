using System.Diagnostics;
using System.Net;
using APIClient.Ticket.Admin.APIClient;
using APIClient.Ticket.CDN.IAPIClient;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DAOImpl;
using Lib.Utils;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.Extensions.Configuration;
using Moq;
using NLog;
using NLog.Config;
using NLog.Targets;
using Service.Admin.Service;
using Xunit;

namespace Security.Tests;

public class ContentDiagnosticsTests
{
    private const string Secret = "synthetic-private-content";

    private sealed class Capture : IDisposable
    {
        private readonly LoggingConfiguration previous = LogManager.Configuration;
        private readonly bool previousThrows = LogManager.ThrowExceptions;
        private readonly TextWriter previousConsole = Console.Out;
        public readonly MemoryTarget Target = new("content-diagnostics") { Layout = "${level:uppercase=true} ${message} ${exception:format=tostring}" };
        public readonly StringWriter ConsoleOutput = new();

        public Capture(bool throwOnWrite = false)
        {
            var config = new LoggingConfiguration();
            config.AddRule(LogLevel.Trace, LogLevel.Fatal, throwOnWrite ? new ThrowingTarget() : Target);
            LogManager.Configuration = config;
            LogManager.ThrowExceptions = throwOnWrite;
            Console.SetOut(ConsoleOutput);
        }

        public void Dispose()
        {
            Console.SetOut(previousConsole);
            LogManager.ThrowExceptions = previousThrows;
            LogManager.Configuration = previous;
            ConsoleOutput.Dispose();
        }
    }

    private sealed class ThrowingTarget : Target
    {
        protected override void Write(LogEventInfo logEvent)
        {
            throw new InvalidOperationException(Secret);
        }
    }

    private sealed class Transport(string outcome) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (outcome == "transport")
            {
                throw new HttpRequestException(Secret);
            }
            return Task.FromResult(new HttpResponseMessage(outcome == "http" ? HttpStatusCode.InternalServerError : HttpStatusCode.OK)
            {
                Content = new StringContent(outcome == "detail"
                    ? "{\"ResponseCode\":1,\"Data\":{\"ShowInfo\":{\"ShowID\":7,\"Description\":\"<p>" + Secret + "</p>\"}}}"
                    : outcome is "http" or "json" ? Secret : "{\"ResponseCode\":1,\"Description\":\"" + Secret + "\"}")
            });
        }
    }

    [Fact]
    public async Task ShowDetailKeepsResultLogWithoutLoggingDescription()
    {
        using var capture = new Capture();
        using var http = new HttpClient(new Transport("detail"));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["APIClient:TicketAPIsAdmin"] = "https://admin.test/" }).Build();
        var result = await new ShowClient(http, config).GetDetailShow(new() { ShowID = 7 });
        Assert.Equal("<p>" + Secret + "</p>", result.ShowInfo.Description);
        Assert.Equal(2, capture.Target.Logs.Count);
        Assert.Contains(capture.Target.Logs, log => log.Contains("Operation=GetDetailShow ResponseCode=1"));
        Assert.DoesNotContain(Secret, string.Join("\n", capture.Target.Logs));
        Assert.DoesNotContain(Secret, capture.ConsoleOutput.ToString());
        Assert.All(capture.Target.Logs, log => Assert.StartsWith("INFO ", log));
    }

    [Fact]
    public async Task ShowDetailParseFailurePreservesInfoAndDoesNotLogStoredContent()
    {
        using var capture = new Capture();
        var previousConfig = Config.configuration;
        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["ImageUrlOptions:ImageRootUrl"] = "https://cdn.test/" }).Build();
        try
        {
            var dao = new Mock<IShowDAO>(MockBehavior.Strict);
            dao.Setup(x => x.GetShowById(It.IsAny<DataAccess.Ticket.DTO.GetShowByIdRequest>()))
                .Returns(new DataAccess.Ticket.DTO.GetShowByIdResponse
                {
                    ResponseCode = 1,
                    ShowInfo = new DataAccess.Ticket.DTO.ShowDto
                    {
                        ShowID = 7, Description = "<p>" + Secret + "</p>",
                        GalleryJson = "[{\"ImageUrl\":\"" + Secret + "\"}"
                    }
                });
            var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).GetDetailShow(new() { ShowID = 7 });
            Assert.Equal(Lib.Utils.Enum.EResponseCode.EXCEPTION.Id, result.ResponseCode);
            Assert.Contains(capture.Target.Logs, log => log.Contains("Show detail failed") && log.Contains("StackTrace="));
            Assert.All(capture.Target.Logs, log => Assert.StartsWith("INFO ", log));
            Assert.DoesNotContain(Secret, string.Join("\n", capture.Target.Logs));
            Assert.DoesNotContain(Secret, capture.ConsoleOutput.ToString());
        }
        finally
        {
            Config.configuration = previousConfig;
        }
    }

    [Theory]
    [InlineData("show-insert", "success")]
    [InlineData("show-insert", "http")]
    [InlineData("show-insert", "json")]
    [InlineData("show-insert", "transport")]
    [InlineData("show-update", "success")]
    [InlineData("show-update", "http")]
    [InlineData("show-update", "json")]
    [InlineData("show-update", "transport")]
    [InlineData("hall", "success")]
    [InlineData("hall", "http")]
    [InlineData("hall", "json")]
    [InlineData("hall", "transport")]
    public async Task RealClientsPreserveInfoEventsAndProtectEditorialPayloads(string operation, string outcome)
    {
        using var capture = new Capture();
        using var activity = new Activity("content-request-test").Start();
        using var http = new HttpClient(new Transport(outcome));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["APIClient:TicketAPIsAdmin"] = "https://admin.test/" }).Build();
        ResponseData? result;
        if (operation == "hall")
        {
            result = await new SystemManageClient(http, config).HallManage_Update(new() { HallId = 42, HallName = Secret, Note = Secret });
        }
        else if (operation == "show-insert")
        {
            result = await new ShowClient(http, config).InsertShow(new() { ShowName = Secret, Description = "<p>" + Secret + "</p>" });
        }
        else
        {
            result = await new ShowClient(http, config).UpdateShow(new() { ShowID = 7, ShowName = Secret, Description = Secret });
        }
        if (outcome == "success")
        {
            Assert.Equal(1, result!.ResponseCode);
            Assert.Equal(Secret, result.Description);
        }
        else
        {
            Assert.True(result == null || result.ResponseCode < 0);
            var failures = capture.Target.Logs.Where(log => log.Contains("HTTP POST failed")).ToArray();
            var log = Assert.Single(failures);
            Assert.StartsWith("INFO ", log);
            Assert.Contains("HTTP POST failed", log);
            Assert.Contains("ResponseType=", log);
            Assert.Contains("CorrelationId=" + activity.TraceId, log);
            if (outcome == "http")
            {
                Assert.Contains(capture.Target.Logs, entry => entry.Contains("HttpStatus=500"));
            }
            else
            {
                Assert.Contains("ExceptionType=", log);
                Assert.Contains("StackTrace=", log);
            }
        }
        Assert.All(capture.Target.Logs, log => Assert.StartsWith("INFO ", log));
        Assert.Contains(capture.Target.Logs, log => log.Contains("requestData :"));
        Assert.Contains(capture.Target.Logs, log => log.Contains("responseData :"));
        foreach (var text in new[] { capture.ConsoleOutput.ToString(), string.Join("\n", capture.Target.Logs) })
        {
            if (operation == "hall")
            {
                Assert.Contains(Secret, text);
            }
            else
            {
                Assert.DoesNotContain(Secret, text);
                Assert.DoesNotContain("<p>", text);
                Assert.DoesNotContain("https://", text);
            }
        }
    }

    [Theory]
    [InlineData("http")]
    [InlineData("transport")]
    public async Task ThrowingDiagnosticsCannotChangeHttpFailureFallback(string outcome)
    {
        using var capture = new Capture(throwOnWrite: true);
        using var http = new HttpClient(new Transport(outcome)) { BaseAddress = new Uri("https://admin.test/") };
        Assert.Null(await http.PostAsync<DataResponsive>(new { Description = Secret }, "v1.0/UpdateShow"));
    }

    [Theory]
    [InlineData("transport")]
    [InlineData("json")]
    public async Task BackgroundUploadRethrowsFailureWithoutDumpingFileOrResponse(string outcome)
    {
        using var capture = new Capture();
        using var http = new HttpClient(new Transport(outcome));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["APIClient:TicketAPIsCDN"] = "https://cdn.test/" }).Build();
        var client = new APIClient.Ticket.CDN.APIClient.MediaClient(http, config);
        var file = new Microsoft.AspNetCore.Http.FormFile(new MemoryStream(new byte[] { 1 }), 0, 1, "File", Secret + ".png")
        {
            Headers = new Microsoft.AspNetCore.Http.HeaderDictionary(), ContentType = "image/png"
        };
        var failure = await Assert.ThrowsAnyAsync<Exception>(() => client.UploadImage(new() { File = file, FilePath = "CMS-Editor" }));
        Assert.IsType(outcome == "transport" ? typeof(HttpRequestException) : typeof(Newtonsoft.Json.JsonReaderException), failure);
        Assert.Contains("Operation=UploadImage", capture.ConsoleOutput.ToString());
        Assert.DoesNotContain(Secret, string.Join("\n", capture.Target.Logs));
    }

    [Fact]
    public async Task HallServicePreservesBaselineExceptionResponseAndDiagnostics()
    {
        using var capture = new Capture();
        var dao = new Mock<ISystemManageDAO>(MockBehavior.Strict);
        dao.Setup(x => x.Hall_ImportSeatMap(It.IsAny<DataAccess.Ticket.DTO.HallImportSeatMap_DbReq>(), It.IsAny<string>()))
            .Throws(new InvalidOperationException(Secret));
        var result = await new SystemManageService(dao.Object, Mock.Of<IMediaClient>()).Hall_ImportSeatMap(new()
            { HallId = 42, Mode = "SAVE", SeatsJson = Secret });
        Assert.Equal(Lib.Utils.Enum.EResponseCode.EXCEPTION.Id, result.ResponseCode);
        Assert.Contains("PublishException", capture.ConsoleOutput.ToString());
        Assert.Contains(capture.Target.Logs, log => log.Contains(Secret));
        Assert.All(capture.Target.Logs, log => Assert.StartsWith("INFO ", log));
    }
}
