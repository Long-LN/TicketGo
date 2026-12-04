using System.Diagnostics;
using APIClient.Ticket.CDN.IAPIClient;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.Extensions.Configuration;
using Model.Admin;
using Moq;
using NLog;
using NLog.Config;
using NLog.Targets;
using Service.Admin.Service;
using Xunit;

namespace Security.Tests;

public class ShowSafeLoggingTests
{
    private const string Secret = "synthetic-editorial-private-marker";

    [Theory]
    [InlineData(false, "success")]
    [InlineData(true, "success")]
    [InlineData(false, "validation")]
    [InlineData(true, "validation")]
    [InlineData(false, "rejected")]
    [InlineData(true, "rejected")]
    [InlineData(false, "throws")]
    [InlineData(true, "throws")]
    [InlineData(true, "read-throws")]
    [InlineData(true, "cleanup-throws")]
    public async Task MutationLogsExcludeUserContentAndKeepSafeDiagnostics(bool update, string outcome)
    {
        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ImageUrlOptions:ImageRootUrl"] = ContentSecurityTests.Root
        }).Build();
        var previousConfiguration = LogManager.Configuration;
        var previousConsole = Console.Out;
        var target = new MemoryTarget("show-diagnostics") { Layout = "${level:uppercase=true} ${message} ${exception:format=tostring}" };
        var configuration = new LoggingConfiguration();
        configuration.AddRule(LogLevel.Trace, LogLevel.Fatal, target);
        using var output = new StringWriter();
        using var activity = new Activity("show-diagnostics-test").Start();
        try
        {
            LogManager.Configuration = configuration;
            Console.SetOut(output);
            var dao = new Mock<IShowDAO>(MockBehavior.Strict);
            var media = new Mock<IMediaClient>(MockBehavior.Strict);
            var oldAvatar = ContentSecurityTests.Root + "Shows/S1/old.png";
            var readCount = 0;
            dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>())).Returns(() =>
            {
                if (outcome == "read-throws")
                {
                    throw new InvalidOperationException(Secret);
                }
                return new GetShowByIdResponse { ResponseCode = 1, ShowInfo = new ShowDto
                {
                    ShowID = 7, ShowCode = "S1", Status = "DRAFT", AvatarUrl = outcome == "cleanup-throws" && ++readCount > 1 ? "" : oldAvatar, Description = ""
                } };
            });
            dao.Setup(x => x.InsertShow(It.IsAny<InsertShowRequest>())).Returns(() =>
            {
                if (outcome == "throws")
                {
                    throw new InvalidOperationException(Secret);
                }
                return new InsertShowResponse { ResponseCode = outcome == "rejected" ? -7 : 1,
                    ResponseMessage = Secret, NewShowID = 7 };
            });
            dao.Setup(x => x.UpdateShow(It.IsAny<UpdateShowRequest>())).Returns(() =>
            {
                if (outcome == "throws")
                {
                    throw new InvalidOperationException(Secret);
                }
                return new BaseActionResponse { ResponseCode = outcome == "rejected" ? -7 : 1, ResponseMessage = Secret };
            });
            media.Setup(x => x.DeleteObject(It.IsAny<APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.DeleteObjectByFullPathRequestData>()))
                .ThrowsAsync(new InvalidOperationException(Secret));
            var description = "<p>" + Secret + "</p><img src='https://external.test/a.png?token=" + Secret + "'>";
            var trailer = outcome == "validation" ? "https://external.test/?token=" + Secret : "";
            var service = new ShowService(dao.Object, media.Object);
            int code;
            string responseDescription;
            if (update)
            {
                var response = await service.UpdateShow(new ShowUpdate_RequestData
                {
                    ShowID = 7, ShowName = Secret, CategoryIdsJson = new() { 1 }, Description = description,
                    TrailerUrl = trailer, AvatarUrl = outcome == "cleanup-throws" ? "" : oldAvatar
                });
                code = response.ResponseCode;
                responseDescription = response.Description;
            }
            else
            {
                var response = await service.InsertShow(new ShowInsert_RequestData
                {
                    ShowName = Secret, CategoryIdsJson = new() { 1 }, Description = description, TrailerUrl = trailer
                });
                code = response.ResponseCode;
                responseDescription = response.Description;
            }
            Assert.Equal(outcome switch
            {
                "validation" => EResponseCode.INPUT_EMPTY_OR_INVALID.Id,
                "throws" or "read-throws" => EResponseCode.EXCEPTION.Id,
                "rejected" => -7,
                _ => 1
            }, code);
            if (outcome is "success" or "rejected" or "cleanup-throws")
            {
                Assert.Equal(Secret, responseDescription);
            }
            LogManager.Flush();
            Assert.NotEmpty(target.Logs);
            Assert.All(target.Logs, log => Assert.StartsWith("INFO ", log));
            foreach (var text in new[] { output.ToString(), string.Join("\n", target.Logs) })
            {
                Assert.DoesNotContain(Secret, text);
                Assert.DoesNotContain("https://", text);
                Assert.DoesNotContain("<img", text);
                Assert.Contains("Operation=" + (update ? "Update" : "Insert"), text);
                Assert.Contains("Stage=Validation", text);
                Assert.Contains("Stage=Result", text);
                Assert.Contains("Code=" + code, text);
                Assert.Contains("CorrelationId=" + activity.TraceId, text);
                if (update || code > 0)
                {
                    Assert.Contains("ShowId=7", text);
                }
                if (outcome.Contains("throws", StringComparison.Ordinal))
                {
                    Assert.Contains("ExceptionType=System.InvalidOperationException", text);
                }
            }
            if (outcome == "cleanup-throws")
            {
                media.Verify(x => x.DeleteObject(It.IsAny<APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.DeleteObjectByFullPathRequestData>()), Times.Once());
            }
        }
        finally
        {
            Console.SetOut(previousConsole);
            LogManager.Configuration = previousConfiguration;
        }
    }
}
