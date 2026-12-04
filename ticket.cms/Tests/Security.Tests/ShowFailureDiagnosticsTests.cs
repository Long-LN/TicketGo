using System.Net;
using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.CDN.APIClient;
using APIClient.Ticket.CDN.IAPIClient;
using CMS.Models;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Hosting;
using APIClient.Ticket.CDN;
using Model.Admin;
using Moq;
using Service.Admin.Service;
using Newtonsoft.Json;
using Xunit;
using CmsShowController = CMS.Controllers.ShowController;
using Request = APIClient.Ticket.Admin.Models.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace Security.Tests;

public class ShowFailureDiagnosticsTests
{
    private const string Root = ContentSecurityTests.Root;
    private const string TrailerMessage = "Link trailer không hợp lệ. Vui lòng kiểm tra định dạng đường dẫn.";
    private const string Secret = "private-token";
    private readonly IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["ImageUrlOptions:ImageRootUrl"] = Root,
        ["APIClient:TicketAPIsCDN"] = "https://cdn.test/"
    }).Build();

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ", true)]
    [InlineData(Root + "Shows/S1/trailer.mp4", true)]
    [InlineData("https://youtube.com/watch?v=dhd06", false)]
    [InlineData("https://vimeo.com/123456789", false)]
    [InlineData("http://www.youtube.com/watch?v=dQw4w9WgXcQ", false)]
    [InlineData(" https://www.youtube.com/watch?v=dQw4w9WgXcQ", false)]
    [InlineData(" ", false)]
    public async Task CmsTrailerOutcomesAndFeedbackStaySymmetric(string? link, bool accepted)
    {
        foreach (var update in new[] { false, true })
        {
            var show = ShowClient();
            var media = new Mock<IMediaClient>(MockBehavior.Strict);
            using var logs = new RecordedLogs();
            using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
            var controller = Controller(show.Object, media.Object, services, logs);
            var request = SaveRequest(update);
            request.TrailerUrl = link;
            var result = Assert.IsType<JsonResult>(await Save(controller, request, update));
            var response = Assert.IsAssignableFrom<ResponseData>(result.Value);
            Assert.Equal(accepted, response.ResponseCode > 0);
            if (accepted)
            {
                if (update)
                {
                    show.Verify(x => x.UpdateShow(It.Is<Request.ShowUpdate>(r => r.TrailerUrl == link)), Times.Once());
                }
                else
                {
                    show.Verify(x => x.InsertShow(It.Is<Request.ShowInsert>(r => r.TrailerUrl == link)), Times.Once());
                }
                Assert.Empty(logs.Entries);
            }
            else
            {
                Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, response.ResponseCode);
                Assert.Equal(TrailerMessage, response.Description);
                Assert.DoesNotContain(show.Invocations, i => i.Method.Name != "GetType");
                Assert.Empty(logs.Entries);
            }
            media.VerifyNoOtherCalls();
        }
    }

    [Theory]
    [InlineData("ShowCode")]
    [InlineData("Avatar")]
    [InlineData("Poster")]
    [InlineData("TrailerUrl")]
    [InlineData("Gallery")]
    public async Task ValidationPriorityAndNoUploadAttemptArePreserved(string firstInvalidField)
    {
        foreach (var update in new[] { false, true })
        {
            using var logs = new RecordedLogs();
            using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
            var show = new Mock<IShowClient>(MockBehavior.Strict);
            var media = new Mock<IMediaClient>(MockBehavior.Strict);
            var request = SaveRequest(update);
            request.ShowCode = firstInvalidField == "ShowCode" ? "../bad" : "S1";
            request.AvatarUrl = firstInvalidField == "Avatar" ? "https://evil.test/a.png" : null;
            request.PosterUrl = firstInvalidField == "Poster" ? "https://evil.test/p.png" : null;
            request.TrailerUrl = firstInvalidField == "Gallery" ? null : "https://evil.test/?token=" + Secret;
            request.GalleryUrlsJson = new() { "https://evil.test/gallery.png" };
            request.PostersImage = new[] { File() };
            var response = Assert.IsType<DataResponsive>(Assert.IsType<JsonResult>(await Save(
                Controller(show.Object, media.Object, services, logs), request, update)).Value);
            Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, response.ResponseCode);
            Assert.Equal(firstInvalidField == "TrailerUrl" ? TrailerMessage : "Đường dẫn media hoặc mã show không hợp lệ.", response.Description);
            Assert.Empty(logs.Entries);
            AssertSafe(logs);
            show.VerifyNoOtherCalls();
            media.VerifyNoOtherCalls();
        }
    }

    [Theory]
    [InlineData("ModelState", "Dữ liệu nhập không hợp lệ.")]
    [InlineData("ShowDetails", "Vui lòng nhập tên show.")]
    [InlineData("MissingShowCode", "Tải tệp hiện cần mã show để xác định thư mục media. Chưa lưu show.")]
    public async Task OrdinaryInputRejectionsKeepFeedbackAndStopWithoutDiagnosticEvents(string boundary, string message)
    {
        foreach (var update in new[] { false, true })
        {
            using var logs = new RecordedLogs();
            using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
            var show = ShowClient();
            var media = new Mock<IMediaClient>(MockBehavior.Strict);
            var controller = Controller(show.Object, media.Object, services, logs);
            var request = SaveRequest(update);
            request.PostersImage = new[] { File() };
            if (boundary == "ModelState")
            {
                controller.ModelState.AddModelError("ShowName", "Invalid");
            }
            else if (boundary == "ShowDetails")
            {
                request.ShowName = "";
            }
            else
            {
                request.ShowCode = "";
            }
            var response = Assert.IsType<DataResponsive>(Assert.IsType<JsonResult>(await Save(controller, request, update)).Value);
            Assert.Equal(-600, response.ResponseCode);
            Assert.Equal(message, response.Description);
            Assert.Empty(logs.Entries);
            show.Verify(x => x.GetDetailShowResult(It.IsAny<Request.ShowGetDetail>()),
                update && boundary == "MissingShowCode" ? Times.Once() : Times.Never());
            show.VerifyNoOtherCalls();
            media.VerifyNoOtherCalls();
        }
    }

    [Theory]
    [InlineData("missingName", "Vui lòng nhập tên show.")]
    [InlineData("blankName", "Vui lòng nhập tên show.")]
    [InlineData("nullName", "Vui lòng nhập tên show.")]
    [InlineData("longName", "Tên show không được vượt quá 150 ký tự.")]
    [InlineData("audience", "Đối tượng không được vượt quá 100 ký tự.")]
    [InlineData("both", "Vui lòng nhập tên show.")]
    public async Task IndependentInputValidationPrecedesFailedDetailRead(string field, string message)
    {
        foreach (var categoriesChanged in new bool?[] { false, true, null })
        {
            using var logs = new RecordedLogs();
            using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
            var show = new Mock<IShowClient>(MockBehavior.Strict);
            show.Setup(x => x.GetDetailShowResult(It.IsAny<Request.ShowGetDetail>()))
                .ReturnsAsync(new DataResponsive<Response.ShowGetDetail>().returnData(-7, "detail offline"));
            var media = new Mock<IMediaClient>(MockBehavior.Strict);
            var request = SaveRequest(true);
            request.CategoriesChanged = categoriesChanged;
            request.CategoryIdsJson = null;
            request.ShowName = field switch
            {
                "missingName" or "both" => "",
                "blankName" => " ",
                "nullName" => null!,
                "longName" => new string('N', 151),
                _ => "Show"
            };
            request.Audience = field is "audience" or "both" ? new string('A', 101) : null;
            request.PostersImage = new[] { File() };
            var response = Assert.IsType<DataResponsive>(Assert.IsType<JsonResult>(await Controller(
                show.Object, media.Object, services, logs).UpdateShow(request)).Value);
            Assert.Equal(-600, response.ResponseCode);
            Assert.Equal(message, response.Description);
            show.Verify(x => x.GetDetailShowResult(It.IsAny<Request.ShowGetDetail>()), Times.Never());
            show.VerifyNoOtherCalls();
            media.VerifyNoOtherCalls();
            Assert.Empty(logs.Entries);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ValidIndependentInputKeepsDetailFailureResponseAndSingleRead(bool categoriesChanged)
    {
        using var logs = new RecordedLogs();
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var failure = new DataResponsive<Response.ShowGetDetail>().returnData(-7, "detail offline");
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        show.Setup(x => x.GetDetailShowResult(It.Is<Request.ShowGetDetail>(r => r.ShowID == 7))).ReturnsAsync(failure);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var request = SaveRequest(true);
        request.ShowName = new string('N', 150);
        request.Audience = new string('A', 100);
        request.CategoriesChanged = categoriesChanged;
        request.CategoryIdsJson = categoriesChanged ? new() { 1 } : null;
        var result = Assert.IsType<JsonResult>(await Controller(show.Object, media.Object, services, logs).UpdateShow(request));
        Assert.Same(failure, result.Value);
        Assert.Equal(-7, failure.ResponseCode);
        show.Verify(x => x.GetDetailShowResult(It.IsAny<Request.ShowGetDetail>()), Times.Once());
        show.VerifyNoOtherCalls();
        media.VerifyNoOtherCalls();
        Assert.Empty(logs.Entries);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ServiceTrailerFeedbackPreservesCodeAndExistingUpdateRead(bool update)
    {
        Config.configuration = configuration;
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>())).Returns(new GetShowByIdResponse
        {
            ResponseCode = 1, ShowInfo = new() { ShowID = 7, Status = "DRAFT" }
        });
        var service = new ShowService(dao.Object, Mock.Of<IMediaClient>());
        ResponseData response = update
            ? await service.UpdateShow(new ShowUpdate_RequestData { ShowID = 7, ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, TrailerUrl = "https://evil.test/?token=" + Secret })
            : await service.InsertShow(new ShowInsert_RequestData { ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, TrailerUrl = "https://evil.test/?token=" + Secret });
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, response.ResponseCode);
        Assert.Equal(TrailerMessage, response.Description);
        dao.Verify(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()), update ? Times.Once() : Times.Never());
        dao.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ", true)]
    [InlineData("https://youtube.com/watch?v=dhd06", false)]
    [InlineData(" ", false)]
    public async Task ServiceTrailerPolicyAndShowCodePriorityStayUnchanged(string? link, bool accepted)
    {
        Config.configuration = configuration;
        foreach (var update in new[] { false, true })
        {
            foreach (var badCode in new[] { false, true })
            {
                var dao = new Mock<IShowDAO>(MockBehavior.Strict);
                dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>())).Returns(new GetShowByIdResponse
                {
                    ResponseCode = 1, ShowInfo = new() { ShowID = 7, Status = "DRAFT" }
                });
                dao.Setup(x => x.InsertShow(It.Is<InsertShowRequest>(r => r.TrailerUrl == link))).Returns(new InsertShowResponse { ResponseCode = 1 });
                dao.Setup(x => x.UpdateShow(It.Is<UpdateShowRequest>(r => r.TrailerUrl == link))).Returns(new BaseActionResponse { ResponseCode = 1 });
                var service = new ShowService(dao.Object, Mock.Of<IMediaClient>());
                ResponseData response = update
                    ? await service.UpdateShow(new ShowUpdate_RequestData { ShowID = 7, ShowCode = badCode ? "../bad" : "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, TrailerUrl = link })
                    : await service.InsertShow(new ShowInsert_RequestData { ShowCode = badCode ? "../bad" : "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, TrailerUrl = link });
                Assert.Equal(accepted && !badCode, response.ResponseCode > 0);
                if (badCode || !accepted)
                {
                    Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, response.ResponseCode);
                    Assert.Equal(badCode ? "Invalid media URL or show code." : TrailerMessage, response.Description);
                    dao.Verify(x => x.InsertShow(It.IsAny<InsertShowRequest>()), Times.Never());
                    dao.Verify(x => x.UpdateShow(It.IsAny<UpdateShowRequest>()), Times.Never());
                }
            }
        }
    }

    [Theory]
    [InlineData("transport", "UPLOAD_TRANSPORT_FAILURE", -6699)]
    [InlineData("http", "UPLOAD_HTTP_FAILURE", -6699)]
    [InlineData("json", "INVALID_UPLOAD_RESPONSE", -6699)]
    [InlineData("application", "CDN_APPLICATION_FAILURE", -1)]
    [InlineData("null", "INVALID_UPLOAD_RESPONSE", -1)]
    [InlineData("url", "INVALID_RETURNED_MEDIA_URL", -1)]
    public async Task RealMediaClientFailuresAreClassifiedWithoutPersistenceOrSensitiveDiagnostics(string mode, string category, int code)
    {
        using var logs = new RecordedLogs();
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        using var http = new HttpClient(new UploadReply(mode));
        var media = new MediaClient(http, configuration, logs.Factory.CreateLogger<MediaClient>());
        var request = SaveRequest(false);
        request.PostersImage = new[] { File() };
        var response = Assert.IsType<DataResponsive>(Assert.IsType<JsonResult>(await Controller(show.Object, media, services, logs).InsertShow(request)).Value);
        Assert.Equal(code, response.ResponseCode);
        var entry = Assert.Single(logs.Entries);
        Assert.Equal(category, entry["FailureCategory"]);
        Assert.Equal("Gallery", entry["MediaRole"]);
        Assert.Equal(1, entry["GalleryIndex"]);
        Assert.Equal(1, entry["GalleryCount"]);
        Assert.Equal("Create", entry["Operation"]);
        Assert.Equal("show-test-correlation", entry["CorrelationId"]);
        if (mode == "http")
        {
            Assert.Equal(500, entry["HttpStatus"]);
        }
        if (mode == "application")
        {
            Assert.Equal(-7, entry["ApplicationCode"]);
        }
        AssertSafe(logs);
        show.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("Avatar")]
    [InlineData("Poster")]
    [InlineData("Gallery")]
    public async Task InvalidEnvelopeHasCorrectRoleAndPreservesFailCode(string role)
    {
        using var logs = new RecordedLogs();
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        media.Setup(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>())).ReturnsAsync(new DataResponsive[] { null! });
        var request = SaveRequest(false);
        if (role == "Avatar")
        {
            request.AvatarImage = File();
        }
        else if (role == "Poster")
        {
            request.PosterImage = File();
        }
        else
        {
            request.PostersImage = new[] { File() };
        }
        var response = Assert.IsType<DataResponsive>(Assert.IsType<JsonResult>(await Controller(show.Object, media.Object, services, logs).InsertShow(request)).Value);
        Assert.Equal(EResponseCode.FAIL.Id, response.ResponseCode);
        var entry = Assert.Single(logs.Entries);
        Assert.Equal("INVALID_UPLOAD_RESPONSE", entry["FailureCategory"]);
        Assert.Equal(role, entry["MediaRole"]);
        AssertSafe(logs);
        show.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HttpFailureDiagnosticsDoNotChangeLegacyApplicationResponseHandling()
    {
        using var logs = new RecordedLogs();
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var show = ShowClient();
        using var http = new HttpClient(new UploadReply("http-valid"));
        var media = new MediaClient(http, configuration, logs.Factory.CreateLogger<MediaClient>());
        var request = SaveRequest(false);
        request.PostersImage = new[] { File() };
        var response = Assert.IsType<DataResponsive<Response.ShowInsert>>(Assert.IsType<JsonResult>(await Controller(show.Object, media, services, logs).InsertShow(request)).Value);
        Assert.Equal(EResponseCode.SUCCESS.Id, response.ResponseCode);
        Assert.Equal("UPLOAD_HTTP_FAILURE", Assert.Single(logs.Entries)["FailureCategory"]);
        show.Verify(x => x.InsertShow(It.Is<Request.ShowInsert>(r => r.GalleryUrlsJson.Single() == Root + "Shows/S1/gallery.png")), Times.Once());
        AssertSafe(logs);
    }

    [Fact]
    public async Task GalleryFailureAfterAvatarAndPosterPreservesOrderAndStopsTheRemainingFiles()
    {
        using var logs = new RecordedLogs();
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var attempted = new List<IFormFile>();
        media.Setup(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>())).ReturnsAsync((MediaRequest.UploadMultiImageRequestData data) =>
        {
            attempted.Add(Assert.Single(data.Files));
            return new[] { attempted.Count < 3
                ? new DataResponsive().returnData(EResponseCode.SUCCESS, thongTinMoRong: Root + $"Shows/S1/image-{attempted.Count}.png")
                : new DataResponsive().returnData(-7, Secret) };
        });
        media.Setup(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>())).ReturnsAsync(new DataResponsive().returnData(EResponseCode.SUCCESS));
        var request = SaveRequest(false);
        request.AvatarImage = File();
        request.PosterImage = File();
        var galleries = new[] { File(), File() };
        request.PostersImage = galleries;
        var response = Assert.IsType<DataResponsive>(Assert.IsType<JsonResult>(await Controller(show.Object, media.Object, services, logs).InsertShow(request)).Value);
        Assert.Equal(EResponseCode.FAIL.Id, response.ResponseCode);
        Assert.Equal(new[] { request.AvatarImage, request.PosterImage, galleries[0] }, attempted);
        var entry = Assert.Single(logs.Entries);
        Assert.Equal("Gallery", entry["MediaRole"]);
        Assert.Equal(1, entry["GalleryIndex"]);
        Assert.Equal(2, entry["GalleryCount"]);
        Assert.Equal("CDN_APPLICATION_FAILURE", entry["FailureCategory"]);
        media.Verify(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()), Times.Exactly(2));
        show.VerifyNoOtherCalls();
        AssertSafe(logs);
    }

    [Fact]
    public async Task SuccessfulUploadsThenUnknownSaveFailureRetainUploadsAndRecordOnlyObservedFailure()
    {
        using var logs = new RecordedLogs();
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var show = ShowClient();
        show.Setup(x => x.InsertShow(It.IsAny<Request.ShowInsert>())).ReturnsAsync(new DataResponsive<Response.ShowInsert>().returnData(-7, "dependency"));
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        media.Setup(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>())).ReturnsAsync(new[]
        {
            new DataResponsive().returnData(EResponseCode.SUCCESS, thongTinMoRong: Root + "Shows/S1/gallery.png")
        });
        var request = SaveRequest(false);
        request.PostersImage = new[] { File() };
        var response = Assert.IsType<DataResponsive<Response.ShowInsert>>(Assert.IsType<JsonResult>(await Controller(show.Object, media.Object, services, logs).InsertShow(request)).Value);
        Assert.Equal(-7, response.ResponseCode);
        Assert.Equal("UPLOAD_SUCCEEDED_SHOW_SAVE_FAILED", Assert.Single(logs.Entries)["FailureCategory"]);
        show.Verify(x => x.InsertShow(It.Is<Request.ShowInsert>(r => r.GalleryUrlsJson.Single() == Root + "Shows/S1/gallery.png")), Times.Once());
        media.Verify(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()), Times.Once());
        media.VerifyNoOtherCalls();
        AssertSafe(logs);
    }

    [Fact]
    public async Task ThrownSaveKeepsOriginalExceptionAndRecordsUncertainOutcomeWithoutCleanup()
    {
        using var logs = new RecordedLogs();
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var show = ShowClient();
        var original = new InvalidOperationException("https://private.test/?token=" + Secret);
        show.Setup(x => x.InsertShow(It.IsAny<Request.ShowInsert>())).ThrowsAsync(original);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        media.Setup(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>())).ReturnsAsync(new[]
        {
            new DataResponsive().returnData(EResponseCode.SUCCESS, thongTinMoRong: Root + "Shows/S1/image.png")
        });
        var request = SaveRequest(false);
        request.PostersImage = new[] { File() };
        Assert.Same(original, await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Controller(show.Object, media.Object, services, logs).InsertShow(request)));
        var entry = Assert.Single(logs.Entries);
        Assert.Equal("UPLOAD_SUCCEEDED_SHOW_SAVE_FAILED", entry["FailureCategory"]);
        Assert.Equal(true, entry["OutcomeUnknown"]);
        Assert.StartsWith("Show save outcome is uncertain.", Assert.IsType<string>(entry["Message"]));
        media.Verify(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()), Times.Once());
        media.VerifyNoOtherCalls();
        AssertSafe(logs);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ServiceValidationNeedsNoDiagnosticLoggerAndPreservesUpdatePrerequisite(bool update)
    {
        Config.configuration = configuration;
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>())).Returns(new GetShowByIdResponse
        {
            ResponseCode = 1, ShowInfo = new() { ShowID = 7, Status = "DRAFT" }
        });
        var logger = new FaultLogger<ShowService>("log");
        using var services = new ServiceCollection()
            .AddSingleton(dao.Object)
            .AddSingleton(Mock.Of<IMediaClient>())
            .AddSingleton<ILogger<ShowService>>(logger)
            .AddTransient<ShowService>()
            .BuildServiceProvider();
        var service = services.GetRequiredService<ShowService>();
        ResponseData response = update
            ? await service.UpdateShow(new ShowUpdate_RequestData { ShowID = 7, ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, TrailerUrl = "https://youtube.com/watch?v=dhd06" })
            : await service.InsertShow(new ShowInsert_RequestData { ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, TrailerUrl = "https://youtube.com/watch?v=dhd06" });
        Assert.Equal(-600, response.ResponseCode);
        Assert.Equal(TrailerMessage, response.Description);
        Assert.Equal(0, logger.LogCalls);
        dao.Verify(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()), update ? Times.Once() : Times.Never());
        dao.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("log")]
    [InlineData("begin")]
    [InlineData("dispose")]
    public async Task P1CmsDiagnosticFaultsPreserveValidationResponseAndPriority(string fault)
    {
        foreach (var update in new[] { false, true })
        {
            foreach (var badCode in new[] { false, true })
            {
                using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
                var show = new Mock<IShowClient>(MockBehavior.Strict);
                var media = new Mock<IMediaClient>(MockBehavior.Strict);
                var logger = new FaultLogger<CmsShowController>(fault);
                var request = SaveRequest(update);
                request.TrailerUrl = "https://youtube.com/watch?v=dhd06";
                request.ShowCode = badCode ? "../bad" : "S1";
                request.PostersImage = new[] { File() };
                var response = Assert.IsType<DataResponsive>(Assert.IsType<JsonResult>(await Save(
                    Controller(show.Object, media.Object, services, null, logger), request, update)).Value);
                Assert.Equal(-600, response.ResponseCode);
                Assert.Equal(badCode ? "Đường dẫn media hoặc mã show không hợp lệ." : TrailerMessage, response.Description);
                Assert.Equal(0, logger.LogCalls);
                Assert.Equal(0, logger.DisposeCalls);
                Assert.Equal(0, logger.ActiveScopeCount);
                show.VerifyNoOtherCalls();
                media.VerifyNoOtherCalls();
            }
        }
    }

    [Theory]
    [InlineData("log", false)]
    [InlineData("log", true)]
    [InlineData("begin", false)]
    [InlineData("begin", true)]
    [InlineData("dispose", false)]
    [InlineData("dispose", true)]
    public async Task P1KnownSaveRejectionCleansEligibleUploadsOnceInOrderDespiteDiagnosticFaults(string fault, bool update)
    {
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var logger = new FaultLogger<CmsShowController>(fault);
        var events = new List<string>();
        var show = ShowClient();
        show.Setup(x => x.InsertShow(It.IsAny<Request.ShowInsert>())).ReturnsAsync(() =>
        {
            events.Add("save");
            return new DataResponsive<Response.ShowInsert>().returnData(-2, "known rejection");
        });
        show.Setup(x => x.UpdateShow(It.IsAny<Request.ShowUpdate>())).ReturnsAsync(() =>
        {
            events.Add("save");
            return new DataResponsive().returnData(-2, "known rejection");
        });
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var uploads = 0;
        media.Setup(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>())).ReturnsAsync(() =>
        {
            uploads++;
            events.Add("upload-" + uploads);
            return new[] { new DataResponsive().returnData(EResponseCode.SUCCESS, thongTinMoRong: Root + $"Shows/S1/image-{uploads}.png") };
        });
        media.Setup(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>())).ReturnsAsync((MediaRequest.DeleteObjectByFullPathRequestData data) =>
        {
            events.Add("delete-" + data.FullPath);
            // Failure feedback during cleanup must not abort the remaining eligible deletions.
            return new DataResponsive().returnData(-7, Secret);
        });
        var request = SaveRequest(update);
        request.AvatarImage = File();
        request.PostersImage = new[] { File(), File() };
        var response = Assert.IsAssignableFrom<ResponseData>(Assert.IsType<JsonResult>(await Save(
            Controller(show.Object, media.Object, services, null, logger), request, update)).Value);
        Assert.Equal(-2, response.ResponseCode);
        Assert.Equal("known rejection", response.Description);
        Assert.Equal(new[] { "upload-1", "upload-2", "upload-3", "save",
            "delete-" + Root + "Shows/S1/image-1.png", "delete-" + Root + "Shows/S1/image-2.png", "delete-" + Root + "Shows/S1/image-3.png" }, events);
        media.Verify(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()), Times.Exactly(3));
        Assert.Equal(fault == "begin" ? 0 : 4, logger.DisposeCalls);
        Assert.Equal(0, logger.ActiveScopeCount);
    }

    [Theory]
    [InlineData("log")]
    [InlineData("dispose")]
    public async Task P1LaterUploadFailurePreservesFailCodeAndCleanupWithFaultyDiagnostics(string fault)
    {
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        media.SetupSequence(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()))
            .ReturnsAsync(new[] { new DataResponsive().returnData(EResponseCode.SUCCESS, thongTinMoRong: Root + "Shows/S1/first.png") })
            .ReturnsAsync(new[] { new DataResponsive().returnData(-7, Secret) });
        media.Setup(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>())).ReturnsAsync(new DataResponsive().returnData(EResponseCode.SUCCESS));
        var request = SaveRequest(false);
        request.PostersImage = new[] { File(), File(), File() };
        var response = Assert.IsType<DataResponsive>(Assert.IsType<JsonResult>(await Controller(
            show.Object, media.Object, services, null, new FaultLogger<CmsShowController>(fault)).InsertShow(request)).Value);
        Assert.Equal(EResponseCode.FAIL.Id, response.ResponseCode);
        Assert.Equal("Tải ảnh thất bại. Chưa lưu show.", response.Description);
        media.Verify(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()), Times.Exactly(2));
        media.Verify(x => x.DeleteObject(It.Is<MediaRequest.DeleteObjectByFullPathRequestData>(r => r.FullPath == Root + "Shows/S1/first.png")), Times.Once());
        media.VerifyNoOtherCalls();
        show.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("log")]
    [InlineData("begin")]
    [InlineData("dispose")]
    public async Task P1DiagnosticFaultsPreserveUnknownSaveOutcomesAndOriginalBusinessException(string fault)
    {
        foreach (var outcome in new[] { "null", "exception", "negative", "success" })
        {
            using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
            var original = new InvalidOperationException("business failure " + Secret);
            var show = ShowClient();
            var save = show.Setup(x => x.InsertShow(It.IsAny<Request.ShowInsert>()));
            if (outcome == "exception")
            {
                save.ThrowsAsync(original);
            }
            else
            {
                save.ReturnsAsync(outcome == "null" ? null! : new DataResponsive<Response.ShowInsert>().returnData(outcome == "success" ? 1 : -7, "save result"));
            }
            var media = new Mock<IMediaClient>(MockBehavior.Strict);
            media.Setup(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>())).ReturnsAsync(new[]
            {
                new DataResponsive().returnData(EResponseCode.SUCCESS, thongTinMoRong: Root + "Shows/S1/image.png")
            });
            var request = SaveRequest(false);
            request.PostersImage = new[] { File() };
            var logger = new FaultLogger<CmsShowController>(fault);
            var controller = Controller(show.Object, media.Object, services, null, logger);
            if (outcome == "exception")
            {
                Assert.Same(original, await Assert.ThrowsAsync<InvalidOperationException>(() => controller.InsertShow(request)));
            }
            else
            {
                var result = Assert.IsType<JsonResult>(await controller.InsertShow(request));
                if (outcome == "null")
                {
                    Assert.Null(result.Value);
                }
                else
                {
                    var response = Assert.IsType<DataResponsive<Response.ShowInsert>>(result.Value);
                    Assert.Equal(outcome == "success" ? 1 : -7, response.ResponseCode);
                    Assert.Equal("save result", response.Description);
                }
            }
            media.Verify(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()), Times.Once());
            media.VerifyNoOtherCalls();
            Assert.Equal(fault == "begin" ? 0 : 2, logger.DisposeCalls);
            Assert.Equal(0, logger.ActiveScopeCount);
        }
    }

    [Fact]
    public async Task P1MultipartTransportExceptionIsNotReplacedByLoggerException()
    {
        var original = new HttpRequestException("transport failure " + Secret);
        var logger = new FaultLogger<MediaClient>("log");
        using var http = new HttpClient(new ThrowingTransport(original)) { BaseAddress = new Uri("https://cdn.test/") };
        Assert.Same(original, await Assert.ThrowsAsync<HttpRequestException>(() => http.PostFormDataAsync<DataResponsive>(
            new MediaRequest.UploadImageRequestData { File = File(), FilePath = "Shows/S1" }, "v1.0/UploadObject", logger)));
        Assert.Equal(1, logger.LogCalls);
    }

    [Theory]
    [InlineData("json")]
    [InlineData("http")]
    public async Task P1MultipartParsingFailureRetainsOriginalParserDetails(string mode)
    {
        using var baselineHttp = new HttpClient(new UploadReply(mode)) { BaseAddress = new Uri("https://cdn.test/") };
        var baseline = await Assert.ThrowsAsync<JsonReaderException>(() => baselineHttp.PostFormDataAsync<DataResponsive>(
            new MediaRequest.UploadImageRequestData { File = File(), FilePath = "Shows/S1" }, "v1.0/UploadObject", NullLogger<MediaClient>.Instance));
        var logger = new FaultLogger<MediaClient>("log");
        using var http = new HttpClient(new UploadReply(mode)) { BaseAddress = new Uri("https://cdn.test/") };
        var actual = await Assert.ThrowsAsync<JsonReaderException>(() => http.PostFormDataAsync<DataResponsive>(
            new MediaRequest.UploadImageRequestData { File = File(), FilePath = "Shows/S1" }, "v1.0/UploadObject", logger));
        Assert.Equal(baseline.Message, actual.Message);
        Assert.Equal(baseline.Path, actual.Path);
        Assert.Equal(baseline.LineNumber, actual.LineNumber);
        Assert.Equal(baseline.LinePosition, actual.LinePosition);
        Assert.Equal(1, logger.LogCalls);
    }

    [Theory]
    [InlineData("http-valid", 1)]
    [InlineData("application", -7)]
    [InlineData("null", 0)]
    public async Task P1MultipartResponseInterpretationSurvivesThrowingLogger(string mode, int expectedCode)
    {
        var logger = new FaultLogger<MediaClient>("log");
        using var http = new HttpClient(new UploadReply(mode)) { BaseAddress = new Uri("https://cdn.test/") };
        var response = await http.PostFormDataAsync<DataResponsive>(new MediaRequest.UploadImageRequestData
        {
            File = File(), FilePath = "Shows/S1"
        }, "v1.0/UploadObject", logger);
        if (mode == "null")
        {
            Assert.Null(response);
        }
        else
        {
            Assert.Equal(expectedCode, response.ResponseCode);
            Assert.Equal(mode == "http-valid" ? Root + "Shows/S1/gallery.png" : "", response.Extend ?? "");
        }
        Assert.Equal(mode == "http-valid" ? 1 : 0, logger.LogCalls);
    }

    [Theory]
    [InlineData("Shows/S1")]
    [InlineData("CMS-Editor")]
    public async Task P1CommonMediaUploadUsesExistingResponseAndSurvivesDiagnosticLoggerFault(string folder)
    {
        var logger = new FaultLogger<MediaClient>("log");
        using var http = new HttpClient(new UploadReply(folder == "Shows/S1" ? "http-valid" : "url"));
        var media = new MediaClient(http, configuration, logger);
        var controller = new CMS.Controllers.CommonController(Mock.Of<IHttpClientFactory>(),
            Mock.Of<ILocationClient>(), media, Mock.Of<ISystemManageClient>());
        var result = Assert.IsType<JsonResult>(await controller.UploadMultiImage(new Model.CDN.UploadMultiImageRequestData
        {
            Files = new() { File() }, FilePath = folder
        }));
        var response = Assert.Single(Assert.IsAssignableFrom<IEnumerable<DataResponsive>>(result.Value));
        Assert.Equal(1, response.ResponseCode);
        Assert.Equal(folder == "Shows/S1" ? 1 : 0, logger.LogCalls);
    }

    [Fact]
    public async Task P1CommonMediaUploadPreservesTransportExceptionIdentity()
    {
        var original = new HttpRequestException("transport failure " + Secret);
        using var http = new HttpClient(new ThrowingTransport(original));
        var media = new MediaClient(http, configuration, new FaultLogger<MediaClient>("log"));
        var controller = new CMS.Controllers.CommonController(Mock.Of<IHttpClientFactory>(),
            Mock.Of<ILocationClient>(), media, Mock.Of<ISystemManageClient>());
        Assert.Same(original, await Assert.ThrowsAsync<HttpRequestException>(() => controller.UploadMultiImage(new Model.CDN.UploadMultiImageRequestData
        {
            Files = new() { File() }, FilePath = "Shows/S1"
        })));
    }

    [Fact]
    public async Task P1DiagnosticMetadataFailureDoesNotRejectBusinessUploadOrLeakItsException()
    {
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var file = File();
        var logger = new FaultLogger<CmsShowController>("metadata");
        var show = ShowClient();
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        media.Setup(x => x.UploadMultiImage(It.Is<MediaRequest.UploadMultiImageRequestData>(r => r.Files.Single() == file)))
            .ReturnsAsync(new[] { new DataResponsive().returnData(EResponseCode.SUCCESS, thongTinMoRong: Root + "Shows/S1/image.png") });
        var request = SaveRequest(false);
        request.PostersImage = new[] { file };
        using var output = new StringWriter();
        var previousConsole = Console.Out;
        DataResponsive<Response.ShowInsert> response;
        try
        {
            Console.SetOut(output);
            response = Assert.IsType<DataResponsive<Response.ShowInsert>>(Assert.IsType<JsonResult>(
                await Controller(show.Object, media.Object, services, null, logger).InsertShow(request)).Value);
        }
        finally
        {
            Console.SetOut(previousConsole);
        }
        Assert.Equal(1, response.ResponseCode);
        Assert.Equal(1, logger.MetadataFailures);
        Assert.Equal(3L, logger.FailedMetadata!["FileSize"]);
        Assert.Equal("Gallery", logger.FailedMetadata["MediaRole"]);
        Assert.Empty(logger.Entries);
        Assert.Equal(0, logger.LogCalls);
        Assert.Equal(0, logger.ActiveScopeCount);
        Assert.DoesNotContain(Secret, JsonConvert.SerializeObject(response));
        Assert.DoesNotContain(Secret, output.ToString());
        Assert.DoesNotContain("https://private.test", output.ToString());
        show.Verify(x => x.InsertShow(It.Is<Request.ShowInsert>(r => r.GalleryUrlsJson!.Single() == Root + "Shows/S1/image.png")), Times.Once());
        media.Verify(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()), Times.Once());
        media.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task P1MultipartBusinessFileFailureIsStillPropagatedWithFaultyDiagnostics()
    {
        var original = new InvalidOperationException("file failure https://private.test/?token=" + Secret);
        var file = new Mock<IFormFile>(MockBehavior.Strict);
        file.SetupGet(x => x.Length).Throws(original);
        using var http = new HttpClient(new UploadReply("http-valid"));
        Assert.Same(original, await Assert.ThrowsAsync<InvalidOperationException>(() => http.PostFormDataAsync<DataResponsive>(
            new MediaRequest.UploadImageRequestData { File = file.Object, FilePath = "Shows/S1" }, "v1.0/UploadObject", new FaultLogger<MediaClient>("log"))));
    }

    [Theory]
    [InlineData("none")]
    [InlineData("dispose")]
    public async Task P1ScopeDisposalAndCorrelationDoNotLeakBetweenOperations(string fault)
    {
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var logger = new FaultLogger<CmsShowController>(fault);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        media.Setup(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()))
            .ReturnsAsync(new[] { new DataResponsive().returnData(-7) });
        var controller = Controller(new Mock<IShowClient>(MockBehavior.Strict).Object,
            media.Object, services, null, logger);
        foreach (var id in new[] { "first-request", "second-request" })
        {
            controller.HttpContext.TraceIdentifier = id;
            var request = SaveRequest(false);
            request.PostersImage = new[] { File() };
            Assert.Equal(-1, Assert.IsType<DataResponsive>(Assert.IsType<JsonResult>(await controller.InsertShow(request)).Value).ResponseCode);
            Assert.Equal(id, logger.Entries.Last()["CorrelationId"]);
            Assert.Equal("Gallery", logger.Entries.Last()["MediaRole"]);
            Assert.Equal(0, logger.ActiveScopeCount);
        }
        Assert.Equal(4, logger.DisposeCalls);
        Assert.Equal(2, logger.LogCalls);
        media.Verify(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()), Times.Exactly(2));
        media.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task P1DependencyInjectionStillActivatesExistingClientServiceAndControllerSignatures()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddConfiguration(configuration);
        builder.Services.AddSingleton<ILogger<MediaClient>>(new FaultLogger<MediaClient>("log"));
        builder.AddTicketAPIsCDNClients();
        builder.Services.AddHttpClient(typeof(IMediaClient).FullName!).ConfigurePrimaryHttpMessageHandler(() => new UploadReply("http-valid"));
        builder.Services.AddSingleton(Mock.Of<IShowDAO>());
        builder.Services.AddScoped<ShowService>();
        builder.Services.AddSingleton<ILogger<CmsShowController>>(new FaultLogger<CmsShowController>("begin"));
        builder.Services.AddSingleton(Mock.Of<IShowClient>());
        builder.Services.AddSingleton(Mock.Of<ICategoryClient>());
        builder.Services.AddScoped<CmsShowController>();
        using var services = builder.Services.BuildServiceProvider();
        using var scope = services.CreateScope();
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ShowService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<CmsShowController>());
        var client = scope.ServiceProvider.GetRequiredService<IMediaClient>();
        var result = Assert.Single(await client.UploadMultiImage(new MediaRequest.UploadMultiImageRequestData
        {
            Files = new() { File() }, FilePath = "Shows/S1"
        }));
        Assert.Equal(1, result.ResponseCode);
    }

    private sealed class ThrowingTransport(Exception original) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromException<HttpResponseMessage>(original);
        }
    }

    private sealed class FaultLogger<T>(string fault) : ILogger<T>
    {
        private readonly LoggerExternalScopeProvider scopes = new();
        private readonly string faultMode = fault;
        public int LogCalls;
        public int DisposeCalls;
        public int ActiveScopeCount;
        public int MetadataFailures;
        public Dictionary<string, object?>? FailedMetadata;
        public List<Dictionary<string, object?>> Entries { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            if (faultMode == "metadata" && state is IEnumerable<KeyValuePair<string, object?>> fields
                && fields.Any(pair => pair.Key == "FileSize"))
            {
                MetadataFailures++;
                FailedMetadata = fields.ToDictionary(pair => pair.Key, pair => pair.Value);
                throw new InvalidOperationException("metadata scope failure https://private.test/?token=" + Secret);
            }
            if (faultMode == "begin")
            {
                throw new InvalidOperationException("scope creation failure " + Secret);
            }
            var scope = scopes.Push(state);
            ActiveScopeCount++;
            return new FaultScope(this, scope);
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            LogCalls++;
            if (faultMode == "log")
            {
                throw new InvalidOperationException("logging failure " + Secret);
            }
            var fields = new Dictionary<string, object?>();
            scopes.ForEachScope((scope, values) =>
            {
                if (scope is IEnumerable<KeyValuePair<string, object?>> pairs)
                {
                    foreach (var pair in pairs)
                    {
                        values[pair.Key] = pair.Value;
                    }
                }
            }, fields);
            Entries.Add(fields);
        }

        private sealed class FaultScope(FaultLogger<T> owner, IDisposable scope) : IDisposable
        {
            public void Dispose()
            {
                owner.DisposeCalls++;
                scope.Dispose();
                owner.ActiveScopeCount--;
                if (owner.faultMode == "dispose")
                {
                    throw new InvalidOperationException("scope disposal failure " + Secret);
                }
            }
        }
    }

    private static SaveShowModel SaveRequest(bool update)
    {
        return new SaveShowModel { ShowID = update ? 7 : 0, ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 } };
    }

    private static Task<IActionResult> Save(CmsShowController controller, SaveShowModel request, bool update)
    {
        return update ? controller.UpdateShow(request) : controller.InsertShow(request);
    }

    private static IFormFile File()
    {
        return new FormFile(new MemoryStream(new byte[] { 1, 2, 3 }), 0, 3, "media", "private-filename.png")
        {
            Headers = new HeaderDictionary(), ContentType = "image/png"
        };
    }

    private static Mock<IShowClient> ShowClient()
    {
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        show.Setup(x => x.GetDetailShowResult(It.IsAny<Request.ShowGetDetail>())).ReturnsAsync(new DataResponsive<Response.ShowGetDetail>().returnData(
            new Response.ShowGetDetail { ShowInfo = new() { ShowID = 7, Status = "DRAFT" } }, EResponseCode.SUCCESS));
        show.Setup(x => x.InsertShow(It.IsAny<Request.ShowInsert>())).ReturnsAsync(new DataResponsive<Response.ShowInsert>().returnData(EResponseCode.SUCCESS));
        show.Setup(x => x.UpdateShow(It.IsAny<Request.ShowUpdate>())).ReturnsAsync(new DataResponsive().returnData(EResponseCode.SUCCESS));
        return show;
    }

    private static CmsShowController Controller(IShowClient show, IMediaClient media, IServiceProvider services, RecordedLogs? logs, ILogger<CmsShowController>? logger = null)
    {
        var http = new DefaultHttpContext { RequestServices = services, TraceIdentifier = "show-test-correlation" };
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        return new CmsShowController(show, media, Mock.Of<ICategoryClient>(), logger ?? logs?.Factory.CreateLogger<CmsShowController>())
        {
            ControllerContext = new() { HttpContext = http }
        };
    }

    private static void AssertSafe(RecordedLogs logs)
    {
        foreach (var entry in logs.Entries)
        {
            var message = Assert.IsType<string>(entry["Message"]);
            Assert.True(new[]
            {
                "Media upload failed.", "Show image upload failed.",
                "Show save failed after image upload.", "Show save outcome is uncertain.",
                "Show image cleanup failed."
            }.Any(prefix => message.StartsWith(prefix, StringComparison.Ordinal)), message);
            var text = string.Join("|", entry.Select(pair => pair.Key + "=" + pair.Value));
            Assert.DoesNotContain("C03", text);
            Assert.DoesNotContain("WP1", text);
            Assert.DoesNotContain("https://", text);
            Assert.DoesNotContain(Secret, text);
            Assert.DoesNotContain("private-filename", text);
            Assert.DoesNotContain("media-payload", text);
            Assert.DoesNotContain("Authorization", text);
            Assert.False(entry.ContainsKey("Exception"));
        }
    }

    private sealed class UploadReply(string mode) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (mode == "transport")
            {
                throw new HttpRequestException("https://cdn.test/?token=" + Secret + " private-filename media-payload");
            }
            var body = mode switch
            {
                "http" or "json" => "https://secret.test/?token=" + Secret + " private-filename media-payload",
                "application" => "{\"ResponseCode\":-7,\"Description\":\"" + Secret + "\"}",
                "null" => "null",
                "url" => "{\"ResponseCode\":1,\"Extend\":\"https://evil.test/a.png?token=" + Secret + "\"}",
                "http-valid" => "{\"ResponseCode\":1,\"Extend\":\"" + Root + "Shows/S1/gallery.png\"}",
                _ => throw new InvalidOperationException()
            };
            return Task.FromResult(new HttpResponseMessage(mode.StartsWith("http", StringComparison.Ordinal) ? HttpStatusCode.InternalServerError : HttpStatusCode.OK)
            {
                Content = new StringContent(body)
            });
        }
    }

    private sealed class RecordedLogs : ILoggerProvider, ISupportExternalScope
    {
        private IExternalScopeProvider scopes = new LoggerExternalScopeProvider();
        public List<Dictionary<string, object?>> Entries { get; } = new();
        public ILoggerFactory Factory { get; }
        private bool disposed;

        public RecordedLogs()
        {
            Factory = LoggerFactory.Create(builder => builder.AddProvider(this));
        }

        public void SetScopeProvider(IExternalScopeProvider scopeProvider)
        {
            scopes = scopeProvider;
        }

        public ILogger CreateLogger(string categoryName)
        {
            return new Recorder(this);
        }

        public void Dispose()
        {
            if (!disposed)
            {
                disposed = true;
                Factory.Dispose();
            }
        }

        private sealed class Recorder(RecordedLogs owner) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull
            {
                return owner.scopes.Push(state);
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                var fields = new Dictionary<string, object?>();
                owner.scopes.ForEachScope((scope, values) =>
                {
                    if (scope is IEnumerable<KeyValuePair<string, object?>> pairs)
                    {
                        foreach (var pair in pairs)
                        {
                            values[pair.Key] = pair.Value;
                        }
                    }
                }, fields);
                if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
                {
                    foreach (var pair in pairs)
                    {
                        fields[pair.Key] = pair.Value;
                    }
                }
                fields["Level"] = logLevel;
                fields["Message"] = formatter(state, exception);
                if (exception != null)
                {
                    fields["Exception"] = exception;
                }
                owner.Entries.Add(fields);
            }
        }
    }
}
