using System.Net;
using System.Security.Claims;
using APIClient.Ticket.Admin.APIClient;
using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.CDN.IAPIClient;
using CMS.Helpers;
using CMS.Models;
using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Model.Admin;
using Model.Admin.Enums;
using Moq;
using Newtonsoft.Json;
using Service.Admin.Service;
using Xunit;
using Request = APIClient.Ticket.Admin.Models.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin;
using CmsShowController = CMS.Controllers.ShowController;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace Security.Tests;

public class ShowManagementTests
{
    [Fact]
    public void ListKeywordIsOptionalInCmsRequest()
    {
        var property = typeof(Request.ShowGetList).GetProperty(nameof(Request.ShowGetList.Keyword))!;
        Assert.Equal(System.Reflection.NullabilityState.Nullable, new System.Reflection.NullabilityInfoContext().Create(property).ReadState);
        Assert.Equal(string.Empty, new Request.ShowGetList().Keyword);
        Assert.Null(new Request.ShowGetList { Keyword = null }.Keyword);
        Assert.Equal("Show", new Request.ShowGetList { Keyword = "Show" }.Keyword);
    }

    [Fact]
    public void PublicShowContractsExcludeEstimatedInputsButAcceptScheduleDateFilters()
    {
        var types = new[] { typeof(SaveShowModel), typeof(ShowInsert_RequestData), typeof(ShowUpdate_RequestData),
            typeof(ShowInfo), typeof(ShowGenaralInfo), typeof(Request.ShowInsert), typeof(Request.ShowUpdate),
            typeof(Response.ShowDto), typeof(Response.ShowGenaralInfo) };
        foreach (var type in types)
        {
            Assert.Null(type.GetProperty("Duration"));
            Assert.Null(type.GetProperty("ExpectedStartDate"));
            Assert.Null(type.GetProperty("ExpectedEndDate"));
        }
        foreach (var type in new[] { typeof(ShowGetList_RequestData), typeof(Request.ShowGetList) })
        {
            Assert.Equal(typeof(DateTime?), type.GetProperty("FromDate")!.PropertyType);
            Assert.Equal(typeof(DateTime?), type.GetProperty("ToDate")!.PropertyType);
        }
        foreach (var type in new[] { typeof(SaveShowModel), typeof(ShowInsert_RequestData), typeof(ShowUpdate_RequestData),
            typeof(Request.ShowInsert), typeof(Request.ShowUpdate), typeof(InsertShowRequest), typeof(UpdateShowRequest) })
        {
            Assert.Null(type.GetProperty("Duration"));
            Assert.Null(type.GetProperty("FirstScheduleTime"));
            Assert.Null(type.GetProperty("LastScheduleTime"));
            Assert.Null(type.GetProperty("ExpectedStartDate"));
            Assert.Null(type.GetProperty("ExpectedEndDate"));
        }
        Assert.NotNull(typeof(ShowInsert_RequestData).GetProperty("OpenDate"));
    }

    private static ShowInsert_RequestData NewShow()
    {
        return new()
        {
            ShowCode = "S1", ShowName = "Show sample", CategoryIdsJson = new() { 1 }, Status = "DRAFT"
        };
    }

    [Theory]
    [InlineData("name")]
    [InlineData("longName")]
    [InlineData("nullCategory")]
    [InlineData("invalidCategory")]
    [InlineData("category")]
    [InlineData("status")]
    public async Task InvalidCreateNeverWrites(string field)
    {
        Config.configuration = new ConfigurationBuilder().Build();
        var request = NewShow();
        if (field == "name")
        {
            request.ShowName = " ";
        }
        if (field == "longName")
        {
            request.ShowName = new string('A', 151);
        }
        if (field == "nullCategory")
        {
            request.CategoryIdsJson = null;
        }
        if (field == "invalidCategory")
        {
            request.CategoryIdsJson = new() { 0 };
        }
        if (field == "category")
        {
            request.CategoryIdsJson = new();
        }
        if (field == "status")
        {
            request.Status = "UPCOMING";
        }
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).InsertShow(request);
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, result.ResponseCode);
        dao.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveIgnoresObsoletePayloadWithoutDurationInWriteDtos()
    {
        Config.configuration = new ConfigurationBuilder().Build();
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()))
            .Returns(new GetShowByIdResponse { ResponseCode = 1, ShowInfo = new() { Status = "DRAFT" } });
        dao.Setup(x => x.InsertShow(It.Is<InsertShowRequest>(r => r.Status == "DRAFT")))
            .Returns(new InsertShowResponse { ResponseCode = 1 });
        dao.Setup(x => x.UpdateShow(It.Is<UpdateShowRequest>(r => r.ShowID == 7)))
            .Returns(new BaseActionResponse { ResponseCode = 1 });
        var payload = Newtonsoft.Json.Linq.JObject.FromObject(NewShow());
        payload["Duration"] = -1;
        payload["ExpectedStartDate"] = "2026-09-02";
        payload["ExpectedEndDate"] = "2026-09-01";
        var service = new ShowService(dao.Object, Mock.Of<IMediaClient>());
        Assert.Equal(1, (await service.InsertShow(payload.ToObject<ShowInsert_RequestData>()!)).ResponseCode);
        payload["ShowID"] = 7;
        Assert.Equal(1, (await service.UpdateShow(payload.ToObject<ShowUpdate_RequestData>()!)).ResponseCode);
        dao.VerifyAll();
    }

    [Fact]
    public async Task ShowStatusesKeepTokensSeparateFromLabelsAndRejectUnknownInput()
    {
        Assert.Equal(new[] { "CLOSED", "DRAFT", "READY" },
            EStatusShow.GetAll().Select(x => x.Id).OrderBy(x => x).ToArray());
        Assert.Same(EStatusShow.READY, EStatusShow.GetById("READY"));
        Assert.Equal("S\u1eb5n s\u00e0ng", EStatusShow.READY.Name);
        foreach (var legacy in new[] { "UPCOMING", "ON_SALE", "RUNNING", "ENDED" })
        {
            Assert.Null(EStatusShow.GetById(legacy));
        }
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var service = new ShowService(dao.Object, Mock.Of<IMediaClient>());
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, (await service.GetListShow(new() { Status = "INVALID" })).ResponseCode);
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, (await service.ChangeStatus(new() { ShowID = 7, Status = "INVALID" })).ResponseCode);
        dao.VerifyNoOtherCalls();

        var show = new Mock<IShowClient>(MockBehavior.Strict);
        show.Setup(x => x.ChangeStatus(It.Is<Request.ShowChangeStatus>(r => r.ShowID == 7 && r.Status == "CLOSED")))
            .ReturnsAsync(new DataResponsive().returnData(-2, "authoritative result"));
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("UserData", JsonConvert.SerializeObject(new Users { UserID = 7, Username = "editor" }))
        }, "test")) };
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        var controller = new CmsShowController(show.Object, Mock.Of<IMediaClient>(), Mock.Of<ICategoryClient>())
            { ControllerContext = new() { HttpContext = http } };
        var result = Assert.IsType<JsonResult>(await controller.ChangeStatus(new() { ShowID = 7, Status = "CLOSED" }));
        Assert.Equal(-2, Assert.IsType<DataResponsive>(result.Value).ResponseCode);
        show.VerifyAll();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-7)]
    public async Task CreateDefaultsToDraftAndPreservesWriteOutcome(int code)
    {
        Config.configuration = new ConfigurationBuilder().Build();
        var dao = new Mock<IShowDAO>();
        dao.Setup(x => x.InsertShow(It.IsAny<InsertShowRequest>())).Returns(new InsertShowResponse { ResponseCode = code, NewShowID = 9, ResponseMessage = "result" });
        var request = NewShow(); request.Status = null;
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).InsertShow(request);
        Assert.Equal(code, result.ResponseCode);
        dao.Verify(x => x.InsertShow(It.Is<InsertShowRequest>(r => r.Status == "DRAFT")), Times.Once);
    }

    [Theory]
    [InlineData("DRAFT")]
    [InlineData("READY")]
    [InlineData("CLOSED")]
    public async Task CanonicalFilterReachesDaoAndPreservesStatus(string status)
    {
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowList(It.Is<GetShowListRequest>(r => r.Status == status)))
            .Returns(new GetShowListResponse
            {
                ResponseCode = 1, TotalRecords = 1,
                Shows = new() { new() { ShowID = 7, Status = status } }
            });
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).GetListShow(new() { Status = status });
        Assert.True(result.ResponseCode > 0);
        Assert.Equal(status, Assert.Single(result.Data.Shows).Status);
        dao.VerifyAll();
    }

    [Theory]
    [InlineData("UPCOMING")]
    [InlineData("ON_SALE")]
    [InlineData("RUNNING")]
    [InlineData("ENDED")]
    public async Task LegacyFilterAndTransitionTargetAreRejectedBeforeDao(string status)
    {
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var service = new ShowService(dao.Object, Mock.Of<IMediaClient>());
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, (await service.GetListShow(new() { Status = status })).ResponseCode);
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, (await service.ChangeStatus(new() { ShowID = 7, Status = status })).ResponseCode);
        dao.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("UPCOMING")]
    [InlineData("ON_SALE")]
    [InlineData("RUNNING")]
    [InlineData("ENDED")]
    [InlineData("UNKNOWN")]
    public async Task LegacyContentSavePreservesRawStatusWithoutTransition(string status)
    {
        Config.configuration = new ConfigurationBuilder().Build();
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.Is<GetShowByIdRequest>(r => r.ShowID == 7)))
            .Returns(new GetShowByIdResponse { ResponseCode = 1, ShowInfo = new() { Status = status } });
        dao.Setup(x => x.UpdateShow(It.Is<UpdateShowRequest>(r => r.ShowID == 7 && r.Status == status)))
            .Returns(new BaseActionResponse { ResponseCode = 1 });
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).UpdateShow(new()
        {
            ShowID = 7, ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, Status = status
        });
        Assert.True(result.ResponseCode > 0);
        dao.VerifyAll();
        dao.Verify(x => x.ChangeStatus(It.IsAny<ChangeShowStatusRequest>()), Times.Never());
    }

    [Theory]
    [InlineData("DRAFT", "READY", true)]
    [InlineData("READY", "CLOSED", true)]
    [InlineData("READY", "DRAFT", false)]
    [InlineData("DRAFT", "CLOSED", false)]
    [InlineData("CLOSED", "READY", false)]
    [InlineData("CLOSED", "DRAFT", false)]
    [InlineData("DRAFT", "DRAFT", true)]
    [InlineData("READY", "READY", true)]
    [InlineData("CLOSED", "CLOSED", true)]
    [InlineData("ENDED", "CLOSED", false)]
    [InlineData("RUNNING", "READY", false)]
    [InlineData("UPCOMING", "READY", false)]
    [InlineData("ON_SALE", "CLOSED", false)]
    [InlineData("READY", "ENDED", false)]
    [InlineData("UNKNOWN", "READY", false)]
    public async Task LifecycleUsesCurrentRecordAndOnlyWritesAllowedTransitions(string current, string target, bool allowed)
    {
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.Is<GetShowByIdRequest>(r => r.ShowID == 7)))
            .Returns(new GetShowByIdResponse { ResponseCode = 1, ShowInfo = new() { Status = current } });
        var writes = allowed && current != target;
        if (writes)
        {
            dao.Setup(x => x.ChangeStatus(It.Is<ChangeShowStatusRequest>(r => r.ShowID == 7 && r.Status == target)))
                .Returns(new BaseActionResponse { ResponseCode = 1 });
        }
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).ChangeStatus(new() { ShowID = 7, Status = target });
        Assert.Equal(allowed, result.ResponseCode > 0);
        if (!allowed)
        {
            Assert.Equal("Chuyển trạng thái không hợp lệ", result.Description);
        }
        dao.Verify(x => x.ChangeStatus(It.IsAny<ChangeShowStatusRequest>()), writes ? Times.Once() : Times.Never());
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public async Task ScheduleTimesPropagateReadOnlyAndRenderReturnedEndpoints(bool hasFirst, bool hasLast, bool equal)
    {
        Config.configuration = new ConfigurationBuilder().Build();
        DateTime? first = hasFirst ? new DateTime(2026, 10, 31, 12, 30, 0) : null;
        DateTime? last = hasLast ? new DateTime(2026, 10, 31, equal ? 12 : 13, equal ? 30 : 40, 0) : null;
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowList(It.IsAny<GetShowListRequest>())).Returns(new GetShowListResponse
        {
            ResponseCode = 1, TotalRecords = 1,
            Shows = new() { new() { ShowID = 7, Status = "READY", FirstScheduleTime = first, LastScheduleTime = last } }
        });
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>())).Returns(new GetShowByIdResponse
        {
            ResponseCode = 1, ShowInfo = new() { ShowID = 7, Status = "READY", FirstScheduleTime = first, LastScheduleTime = last }
        });
        var service = new ShowService(dao.Object, Mock.Of<IMediaClient>());
        var list = await service.GetListShow(new());
        var detail = await service.GetDetailShow(new() { ShowID = 7 });
        Assert.Equal(1, detail.ResponseCode);
        var clientList = JsonConvert.DeserializeObject<DataResponsive<Response.ShowGetList>>(JsonConvert.SerializeObject(list))!;
        var clientDetail = JsonConvert.DeserializeObject<DataResponsive<Response.ShowGetDetail>>(JsonConvert.SerializeObject(detail))!;
        Assert.Equal(first, Assert.Single(clientList.Data.Shows).FirstScheduleTime);
        Assert.Equal(last, clientList.Data.Shows.Single().LastScheduleTime);
        Assert.Equal(first, clientDetail.Data.ShowInfo.FirstScheduleTime);
        Assert.Equal(last, clientDetail.Data.ShowInfo.LastScheduleTime);

        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = new DefaultHttpContext { Session = Mock.Of<ISession>() } });
        var item = new Microsoft.AspNetCore.Razor.Hosting.RazorCompiledItemLoader().LoadItems(typeof(CmsShowController).Assembly)
            .Single(x => x.Identifier == "/Views/Show/ShowGetList.cshtml");
        var page = (Microsoft.AspNetCore.Mvc.Razor.RazorPage<Response.ShowGetList>)Activator.CreateInstance(item.Type)!;
        using var writer = new StringWriter();
        var viewData = new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary<Response.ShowGetList>(
            new EmptyModelMetadataProvider(), new ModelStateDictionary()) { Model = clientList.Data };
        viewData["PageIndex"] = 1;
        viewData["PageSize"] = 20;
        page.ViewData = viewData;
        page.HtmlEncoder = System.Text.Encodings.Web.HtmlEncoder.Default;
        page.ViewContext = new Microsoft.AspNetCore.Mvc.Rendering.ViewContext { Writer = writer, ViewData = viewData };
        await page.ExecuteAsync();
        var html = WebUtility.HtmlDecode(writer.ToString());
        var cell = System.Text.RegularExpressions.Regex.Match(html, "<td class=\"show-performance-time\">(.*?)</td>",
            System.Text.RegularExpressions.RegexOptions.Singleline).Groups[1].Value;
        Assert.Contains("Thời gian diễn", html);
        Assert.DoesNotContain("Thời gian dự kiến", html);
        if (first == null && last == null)
        {
            Assert.Contains("—", cell);
        }
        var expectedTimes = new[] { first, last }.Where(time => time.HasValue).Distinct().ToArray();
        foreach (var time in expectedTimes)
        {
            Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(cell, time!.Value.ToString("dd/MM/yyyy HH:mm")).Count);
        }
        Assert.Equal(hasFirst && hasLast && !equal, cell.Contains("show-time-separator"));
        Assert.DoesNotContain("<input", cell);
        dao.VerifyAll();
    }

    [Theory]
    [InlineData("DRAFT", true)]
    [InlineData("READY", false)]
    [InlineData("UPCOMING", false)]
    [InlineData("ON_SALE", false)]
    [InlineData("RUNNING", false)]
    [InlineData("ENDED", false)]
    [InlineData("CLOSED", false)]
    public async Task CreateStatusIsDraftOnly(string status, bool allowed)
    {
        Config.configuration = new ConfigurationBuilder().Build();
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        if (allowed)
        {
            dao.Setup(x => x.InsertShow(It.Is<InsertShowRequest>(r => r.Status == status)))
                .Returns(new InsertShowResponse { ResponseCode = 1, NewShowID = 9 });
        }
        var request = NewShow(); request.Status = status; request.ShowName = new string('A', 150);
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).InsertShow(request);
        Assert.Equal(allowed, result.ResponseCode > 0);
        if (allowed)
        {
            dao.VerifyAll();
        }
        else { Assert.Equal("Chuyển trạng thái không hợp lệ", result.Description); dao.VerifyNoOtherCalls(); }
    }

    [Theory]
    [InlineData("READY")]
    [InlineData("CLOSED")]
    [InlineData("UPCOMING")]
    [InlineData("ON_SALE")]
    [InlineData("RUNNING")]
    [InlineData("ENDED")]
    public async Task CmsCreateRejectsNonDraftStatusBeforeUploadsOrWrites(string status)
    {
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        using var services = new ServiceCollection().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build()).BuildServiceProvider();
        var controller = new CmsShowController(show.Object, media.Object, Mock.Of<ICategoryClient>())
        {
            ControllerContext = new() { HttpContext = new DefaultHttpContext { RequestServices = services } }
        };
        var result = Assert.IsType<JsonResult>(await controller.InsertShow(new()
        {
            ShowName = "Show", CategoryIdsJson = new() { 1 }, Status = status
        }));
        var response = Assert.IsType<DataResponsive>(result.Value);
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, response.ResponseCode);
        Assert.Equal("Chuyển trạng thái không hợp lệ", response.Description);
        show.VerifyNoOtherCalls();
        media.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(-2)]
    [InlineData(-7)]
    [InlineData(0)]
    [InlineData(2)]
    public async Task ReadyClosePreservesAuthoritativeSpResult(int code)
    {
        var message = code > 0 ? "Show closed" : "Schedules are not terminal";
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.Is<GetShowByIdRequest>(r => r.ShowID == 7)))
            .Returns(new GetShowByIdResponse { ResponseCode = 1, ShowInfo = new() { Status = "READY" } });
        dao.Setup(x => x.ChangeStatus(It.Is<ChangeShowStatusRequest>(r => r.ShowID == 7 && r.Status == "CLOSED")))
            .Returns(new BaseActionResponse { ResponseCode = code, ResponseMessage = message });
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).ChangeStatus(new() { ShowID = 7, Status = "CLOSED" });
        Assert.Equal(code, result.ResponseCode);
        Assert.Equal(message, result.Description);
        dao.VerifyAll();
    }

    [Fact]
    public async Task UpdateCannotBypassStatusAction()
    {
        Config.configuration = new ConfigurationBuilder().Build();
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>())).Returns(new GetShowByIdResponse { ResponseCode = 1, ShowInfo = new() { Status = "DRAFT" } });
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).UpdateShow(new() { ShowID = 7, ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, Status = "RUNNING" });
        Assert.True(result.ResponseCode < 0);
        dao.Verify(x => x.UpdateShow(It.IsAny<UpdateShowRequest>()), Times.Never());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-2)]
    [InlineData(-7)]
    [InlineData(0)]
    public async Task DeleteReadsCanonicalStateAndPreservesRejection(int code)
    {
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()))
            .Returns(new GetShowByIdResponse { ResponseCode = 1, ShowInfo = new ShowDto { ShowID = 7 } });
        dao.Setup(x => x.DeleteShow(It.Is<DeleteShowRequest>(r => r.ShowID == 7 && r.ModifiedBy == "editor")))
            .Returns(new BaseActionResponse { ResponseCode = code, ResponseMessage = "database result" });
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).DeleteShow(new() { ShowID = 7, ModifiedBy = "editor" });
        Assert.Equal(code, result.ResponseCode);
        Assert.Equal("database result", result.Description);
        dao.Verify(x => x.DeleteShow(It.IsAny<DeleteShowRequest>()), Times.Once());
        dao.Verify(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()), Times.Once());
        dao.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task DeleteRejectsInvalidIdWithoutCallingDao(int id)
    {
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).DeleteShow(new() { ShowID = id });
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, result.ResponseCode);
        dao.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-2)]
    public async Task DeleteClientPreservesDatabaseResult(int code)
    {
        using var http = new HttpClient(new ReplyHandler(JsonConvert.SerializeObject(new { ResponseCode = code, Description = "database result" }), 200));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["APIClient:TicketAPIsAdmin"] = "https://admin.test/" }).Build();
        var result = await new ShowClient(http, config).DeleteShow(new() { ShowID = 7 });
        Assert.Equal(code, result.ResponseCode);
        Assert.Equal("database result", result.Description);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 0)]
    [InlineData(false, 3)]
    [InlineData(true, 3)]
    [InlineData(false, null)]
    [InlineData(true, null)]
    public async Task ListRendersScheduleCountAndDeleteDistinguishesPermissionFromEligibility(bool canDelete, int? count)
    {
        var permission = System.Text.Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new UserFunction { IsDelete = canDelete, IsUpdate = true }));
        var session = new Mock<ISession>();
        session.Setup(x => x.TryGetValue("Permission", out permission)).Returns(true);
        var http = new DefaultHttpContext { Session = session.Object };
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        var item = new Microsoft.AspNetCore.Razor.Hosting.RazorCompiledItemLoader().LoadItems(typeof(CmsShowController).Assembly)
            .Single(x => x.Identifier == "/Views/Show/ShowGetList.cshtml");
        var page = (Microsoft.AspNetCore.Mvc.Razor.RazorPage<Response.ShowGetList>)Activator.CreateInstance(item.Type)!;
        using var writer = new StringWriter();
        var viewData = new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary<Response.ShowGetList>(
            new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(), new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary())
        {
            Model = new Response.ShowGetList { TotalRecords = 1, Shows = new() { new() { ShowID = 7, Status = "DRAFT", ScheduleCount = count, CategoryNames = new() } } }
        };
        viewData["PageIndex"] = 1;
        viewData["PageSize"] = 20;
        page.ViewData = viewData;
        page.HtmlEncoder = System.Text.Encodings.Web.HtmlEncoder.Default;
        page.ViewContext = new Microsoft.AspNetCore.Mvc.Rendering.ViewContext { HttpContext = http, Writer = writer, ViewData = viewData };
        await page.ExecuteAsync();
        var html = writer.ToString();
        Assert.Equal(canDelete && count == 0, html.Contains("onclick=\"deleteShow(7, this)\""));
        var deleteButton = System.Text.RegularExpressions.Regex.Match(html, "<button[^>]*cms-action-delete[^>]*>.*?</button>", System.Text.RegularExpressions.RegexOptions.Singleline).Value;
        Assert.Equal(canDelete, !string.IsNullOrEmpty(deleteButton));
        if (canDelete)
        {
            Assert.Contains("type=\"button\"", deleteButton);
            Assert.Contains("cms-action-delete btn-danger text-white", deleteButton);
            Assert.Contains("fas fa-trash", deleteButton);
            Assert.Equal(count != 0, System.Text.RegularExpressions.Regex.IsMatch(deleteButton, "\\sdisabled(?:\\s|=|>)"));
            var expectedTitle = count == 0 ? "Xóa" : count > 0
                ? "Không thể xóa Show đã có lịch diễn."
                : "Chưa xác định được số lịch diễn của Show.";
            Assert.Contains($"title=\"{System.Text.Encodings.Web.HtmlEncoder.Default.Encode(expectedTitle)}\"", deleteButton);
            if (count != 0)
            {
                Assert.DoesNotContain("onclick=", deleteButton);
            }
        }
        var countCell = System.Text.RegularExpressions.Regex.Match(html, "<td class=\"show-schedule-column\">(.*?)</td>").Groups[1].Value;
        var expectedCount = count.HasValue ? count.Value.ToString() : "Chưa có dữ liệu";
        Assert.Contains($">{System.Text.Encodings.Web.HtmlEncoder.Default.Encode(expectedCount)}</span>", countCell);
        Assert.Equal(count > 0, countCell.Contains("has-schedules"));
        Assert.Contains("onclick=\"editShow(7, true)\"", html);
        Assert.Contains("onclick=\"editShow(7, false)\"", html);
        Assert.Contains("data-current-status=\"DRAFT\"", html);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(50)]
    [InlineData(100)]
    [InlineData(101)]
    public async Task AudienceWriteMappingPreservesOptionalValueAndEnforcesMaximum(int? length)
    {
        Config.configuration = new ConfigurationBuilder().Build();
        var audience = length.HasValue ? new string('A', length.Value) : null;
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()))
            .Returns(new GetShowByIdResponse { ResponseCode = 1, ShowInfo = new() { Status = "DRAFT" } });
        if (length != 101)
        {
            dao.Setup(x => x.InsertShow(It.Is<InsertShowRequest>(r => r.TargetAudience == audience)))
                .Returns(new InsertShowResponse { ResponseCode = 1 });
            dao.Setup(x => x.UpdateShow(It.Is<UpdateShowRequest>(r => r.TargetAudience == audience)))
                .Returns(new BaseActionResponse { ResponseCode = 1 });
        }
        var service = new ShowService(dao.Object, Mock.Of<IMediaClient>());
        var request = NewShow(); request.Audience = audience;
        var insert = await service.InsertShow(request);
        var update = await service.UpdateShow(new() { ShowID = 7, ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, Audience = audience });
        Assert.Equal(length != 101, insert.ResponseCode > 0);
        Assert.Equal(length != 101, update.ResponseCode > 0);
        dao.Verify(x => x.InsertShow(It.IsAny<InsertShowRequest>()), length == 101 ? Times.Never() : Times.Once());
        dao.Verify(x => x.UpdateShow(It.IsAny<UpdateShowRequest>()), length == 101 ? Times.Never() : Times.Once());
        if (length == 101)
        {
            dao.Verify(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()), Times.Once());
            dao.VerifyNoOtherCalls();
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task ScheduleDateFiltersReachDaoThroughClientRequest(bool hasFrom, bool hasTo)
    {
        DateTime? from = hasFrom ? new DateTime(2026, 10, 31) : null;
        DateTime? to = hasTo ? new DateTime(2026, 11, 1) : null;
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowList(It.Is<GetShowListRequest>(r => r.FromDate == from && r.ToDate == to
            && r.Status == "READY" && r.Keyword == "Show" && r.CategoryId == 1 && r.PageIndex == 1 && r.PageSize == 10)))
            .Returns(new GetShowListResponse { ResponseCode = 1 });
        var request = JsonConvert.DeserializeObject<ShowGetList_RequestData>(JsonConvert.SerializeObject(
            new Request.ShowGetList { FromDate = from, ToDate = to, Status = "READY", Keyword = "Show", CategoryId = 1 }))!;
        Assert.Equal(1, (await new ShowService(dao.Object, Mock.Of<IMediaClient>()).GetListShow(request)).ResponseCode);
        dao.VerifyAll();
    }

    [Fact]
    public async Task ReversedScheduleDateFilterDoesNotCallDao()
    {
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).GetListShow(
            new() { FromDate = new(2026, 11, 1), ToDate = new(2026, 10, 31) });
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, result.ResponseCode);
        dao.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task InsertPropagatesAuthoritativeSpFailureWithoutDurationInput()
    {
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        const string message = "Thông báo lỗi từ thủ tục";
        dao.Setup(x => x.InsertShow(It.Is<InsertShowRequest>(r => r.Status == "DRAFT")))
            .Returns(new InsertShowResponse { ResponseCode = -3, ResponseMessage = message });
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).InsertShow(NewShow());
        Assert.Equal(-3, result.ResponseCode);
        Assert.Equal(message, result.Description);
        dao.VerifyAll();
    }

    [Theory]
    [InlineData(3)]
    [InlineData(0)]
    [InlineData(null)]
    public async Task ListFiltersReachDaoAndReadProjectionsReachClient(int? count)
    {
        var audience = new string('A', 100);
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowList(It.Is<GetShowListRequest>(r => r.Status == "READY" && r.ShowType == "1,2,5" && r.CategoryId == null && r.TargetAudience == audience && r.FromDate == null && r.ToDate == null)))
            .Returns(new GetShowListResponse { ResponseCode = 1, ResponseMessage = "list result", TotalRecords = 23, Shows = new() { new() { ScheduleCount = count, TargetAudience = audience, ShowType = "1,2,5", SubTitle = "Subtitle", Producer = "Producer", SuitableVenue = "Venue", WorkOrigin = "Origin", CoreValuesJson = "[1]", RolesJson = "[]" } } });
        var request = JsonConvert.DeserializeObject<ShowGetList_RequestData>(JsonConvert.SerializeObject(new Request.ShowGetList { Status = "READY", ShowType = "1,2,5", Audience = audience }))!;
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).GetListShow(request);
        Assert.True(result.ResponseCode > 0);
        Assert.Equal(audience, Assert.Single(result.Data.Shows).Audience);
        using var http = new HttpClient(new ReplyHandler(JsonConvert.SerializeObject(result), 200));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["APIClient:TicketAPIsAdmin"] = "https://admin.test/" }).Build();
        var client = await new ShowClient(http, config).GetListShowResult(new());
        var show = Assert.Single(client.Data.Shows);
        Assert.Equal(audience, show.Audience);
        Assert.Equal("list result", client.Description);
        Assert.Equal(23, client.Data.TotalRecords);
        Assert.Equal("1,2,5", show.ShowType);
        Assert.Equal("Subtitle", show.SubTitle);
        Assert.Equal("Producer", show.Producer);
        Assert.Equal("Venue", show.SuitableVenue);
        Assert.Equal("Origin", show.WorkOrigin);
        Assert.Equal("[1]", show.CoreValuesJson);
        Assert.Equal("[]", show.RolesJson);
        Assert.Equal(count, show.ScheduleCount);
        dao.VerifyAll();
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(7, 100)]
    [InlineData(0, 101)]
    [InlineData(7, 101)]
    public async Task CmsPreservesAudienceAndRejectsOversizeBeforeWrite(int id, int length)
    {
        var audience = new string('A', length);
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        show.Setup(x => x.GetDetailShowResult(It.IsAny<Request.ShowGetDetail>()))
            .ReturnsAsync(new DataResponsive<Response.ShowGetDetail>().returnData(new Response.ShowGetDetail { ShowInfo = new() { ShowID = id, Status = "DRAFT", Audience = audience, SubTitle = "Subtitle", Producer = "Producer", SuitableVenue = "Venue", WorkOrigin = "Origin", CoreValuesJson = "[1]", RolesJson = "[]" } }, EResponseCode.SUCCESS));
        show.Setup(x => x.InsertShow(It.Is<Request.ShowInsert>(r => r.Audience == audience)))
            .ReturnsAsync(new DataResponsive<Response.ShowInsert>().returnData(EResponseCode.SUCCESS));
        show.Setup(x => x.UpdateShow(It.Is<Request.ShowUpdate>(r => r.Audience == audience && r.SubTitle == "Subtitle" && r.Producer == "Producer" && r.SuitableVenue == "Venue" && r.WorkOrigin == "Origin" && r.CoreValuesJson == "[1]" && r.RolesJson == "[]")))
            .ReturnsAsync(new DataResponsive().returnData(EResponseCode.SUCCESS));
        using var services = new ServiceCollection().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build()).BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = services };
        http.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("UserData", JsonConvert.SerializeObject(new Users { UserID = 7, Username = "editor" })) }, "test"));
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        var controller = new CmsShowController(show.Object, media.Object, Mock.Of<ICategoryClient>()) { ControllerContext = new() { HttpContext = http } };
        var request = new SaveShowModel { ShowID = id, ShowCode = null, ShowName = "Show", CategoryIdsJson = new() { 1 }, Audience = audience };
        var result = Assert.IsType<JsonResult>(id == 0 ? await controller.InsertShow(request) : await controller.UpdateShow(request));
        var code = (int)Newtonsoft.Json.Linq.JObject.FromObject(result.Value!)["ResponseCode"]!;
        Assert.Equal(length == 100, code > 0);
        show.Verify(x => x.InsertShow(It.IsAny<Request.ShowInsert>()), id == 0 && length == 100 ? Times.Once() : Times.Never());
        show.Verify(x => x.UpdateShow(It.IsAny<Request.ShowUpdate>()), id != 0 && length == 100 ? Times.Once() : Times.Never());
        media.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("null")]
    [InlineData("empty")]
    [InlineData("items")]
    [InlineData("clearForm")]
    public async Task CmsUpdatePreservesPosterIndependentOfGallery(string mode)
    {
        var poster = ContentSecurityTests.Root + "Shows/S1/poster.jpg";
        var gallery = mode == "items" ? new List<string> { ContentSecurityTests.Root + "Shows/S1/other.jpg" } : mode == "empty" ? new List<string>() : null;
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        show.Setup(x => x.GetDetailShowResult(It.IsAny<Request.ShowGetDetail>()))
            .ReturnsAsync(new DataResponsive<Response.ShowGetDetail>().returnData(
                new Response.ShowGetDetail { ShowInfo = new() { ShowID = 7, Status = "DRAFT", PosterUrl = poster, CoreValuesJson = "{broken", RolesJson = "[{\"title\":\"Stored\",\"extra\":1}]", GalleryUrlsJson = new() { ContentSecurityTests.Root + "Shows/S1/old.jpg" } } }, EResponseCode.SUCCESS));
        Request.ShowUpdate? sent = null;
        show.Setup(x => x.UpdateShow(It.IsAny<Request.ShowUpdate>()))
            .Callback<Request.ShowUpdate>(request => sent = request)
            .ReturnsAsync(new DataResponsive().returnData(EResponseCode.SUCCESS));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ImageUrlOptions:ImageRootUrl"] = ContentSecurityTests.Root
        }).Build();
        using var services = new ServiceCollection().AddSingleton<IConfiguration>(config).BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = services };
        http.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("UserData", JsonConvert.SerializeObject(new Users { UserID = 7, Username = "editor" }))
        }, "test"));
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        var controller = new CmsShowController(show.Object, Mock.Of<IMediaClient>(), Mock.Of<ICategoryClient>())
        {
            ControllerContext = new() { HttpContext = http }
        };

        var result = Assert.IsType<JsonResult>(await controller.UpdateShow(new SaveShowModel
        {
            ShowID = 7, ShowName = "Show", CategoryIdsJson = new() { 1, 2, 5 }, GalleryUrlsJson = gallery, GalleryChanged = mode == "clearForm"
        }));

        Assert.True(Assert.IsType<DataResponsive>(result.Value).ResponseCode > 0);
        Assert.NotNull(sent);
        Assert.Equal(poster, sent.PosterUrl);
        if (mode == "clearForm")
        {
            Assert.Empty(sent.GalleryUrlsJson!);
        }
        else
        {
            Assert.Equal(gallery, sent.GalleryUrlsJson);
        }
        Assert.Equal("{broken", sent.CoreValuesJson);
        Assert.Equal("[{\"title\":\"Stored\",\"extra\":1}]", sent.RolesJson);
        Assert.Equal(new[] { 1, 2, 5 }, sent.CategoryIdsJson);
        show.VerifyAll();
    }

    [Fact]
    public void CmsContentAdapterSupportsRoundTripEmptyAndMalformedStorage()
    {
        var values = new List<ShowCoreValue> { new() { Text = "Courage <text>", Icon = "fa-star" } };
        var roles = new List<ShowRole> { new() { Icon = "fa-user", Title = "Director", Content = "Name" } };
        var valuesJson = ShowContent.Write(values);
        var rolesJson = ShowContent.Write(roles);
        Assert.Equal("Courage <text>", Assert.Single(ShowContent.Read<ShowCoreValue>(valuesJson)!).Text);
        Assert.Equal("fa-star", (string?)Newtonsoft.Json.Linq.JArray.Parse(valuesJson!)[0]["icon"]);
        var role = Assert.Single(ShowContent.Read<ShowRole>(rolesJson)!);
        Assert.Equal(("fa-user", "Director", "Name"), (role.Icon, role.Title, role.Content));
        Assert.Null(ShowContent.Write<ShowRole>(null));
        Assert.Null(ShowContent.Write(new List<ShowCoreValue>()));
        Assert.Empty(ShowContent.Read<ShowRole>(null)!);
        Assert.Empty(ShowContent.Read<ShowCoreValue>("[]")!);
        Assert.Null(ShowContent.Read<ShowCoreValue>("{broken"));
        Assert.Null(ShowContent.Read<ShowRole>("{}"));
        Assert.Null(ShowContent.Read<ShowRole>("[null]"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public async Task CmsConfirmedContentRoundTripsAndUpdatesWithoutTouchingPoster(int id)
    {
        var detail = new Response.ShowDto
        {
            ShowID = id, Status = "DRAFT", SubTitle = "Old", Producer = "Producer", SuitableVenue = "Venue", WorkOrigin = "Origin",
            CoreValuesJson = "[{\"text\":\"Courage\",\"icon\":\"fa-star\"}]",
            RolesJson = "[{\"icon\":\"fa-user\",\"title\":\"Director\",\"content\":\"Name\"}]",
            Director = "Stored director", Performers = "Stored performers",
            CategoryIdsJson = new() { 1, 2, 5 }, PosterUrl = ContentSecurityTests.Root + "Shows/S1/poster.jpg"
        };
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        show.Setup(x => x.GetDetailShowResult(It.IsAny<Request.ShowGetDetail>()))
            .ReturnsAsync(new DataResponsive<Response.ShowGetDetail>().returnData(new() { ShowInfo = detail }, EResponseCode.SUCCESS));
        show.Setup(x => x.GetCategoryListResult()).ReturnsAsync(new DataResponsive<List<Response.CategoryDto>>().returnData(
            ShowFormTests.CategoryList(), EResponseCode.SUCCESS));
        object? sent = null;
        show.Setup(x => x.InsertShow(It.IsAny<Request.ShowInsert>())).Callback<Request.ShowInsert>(r => sent = r)
            .ReturnsAsync(new DataResponsive<Response.ShowInsert>().returnData(EResponseCode.SUCCESS));
        show.Setup(x => x.UpdateShow(It.IsAny<Request.ShowUpdate>())).Callback<Request.ShowUpdate>(r => sent = r)
            .ReturnsAsync(new DataResponsive().returnData(EResponseCode.SUCCESS));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ImageUrlOptions:ImageRootUrl"] = ContentSecurityTests.Root }).Build();
        using var services = new ServiceCollection().AddSingleton<IConfiguration>(config).BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = services, User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("UserData", JsonConvert.SerializeObject(new Users { UserID = 7, Username = "editor" })) }, "test")) };
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        var controller = new CmsShowController(show.Object, Mock.Of<IMediaClient>(), Mock.Of<ICategoryClient>()) { ControllerContext = new() { HttpContext = http } };
        controller.TempData = new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(http, Mock.Of<Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataProvider>());
        var view = Assert.IsType<PartialViewResult>(id == 0 ? await controller.ShowCreate() : await controller.ShowEdit(new() { ShowID = id }));
        var model = Assert.IsType<Response.ShowDto>(view.Model);
        if (id > 0)
        {
            Assert.Equal(new[] { 1, 2, 5 }, model.CategoryIdsJson);
            Assert.Equal("Old", model.SubTitle);
            Assert.Equal("Courage", Assert.Single(ShowContent.Read<ShowCoreValue>(model.CoreValuesJson)!).Text);
            Assert.Equal("Name", Assert.Single(ShowContent.Read<ShowRole>(model.RolesJson)!).Content);
        }
        var input = new SaveShowModel
        {
            ShowID = id, ShowName = "Show", CategoryIdsJson = new() { 1, 2, 5 }, DetailsSubmitted = true,
            SubTitle = "Changed", Producer = "Producer", SuitableVenue = "Venue", WorkOrigin = null,
            CoreValuesChanged = true, CoreValues = new() { new() { Text = "New value", Icon = "fa-heart" } },
            RolesChanged = true, Roles = new(), Director = "Keep director", Performers = "Keep performers",
            GalleryUrlsJson = new() { ContentSecurityTests.Root + "Shows/S1/gallery.jpg" }
        };
        var result = Assert.IsType<JsonResult>(id == 0 ? await controller.InsertShow(input) : await controller.UpdateShow(input));
        Assert.True((int)Newtonsoft.Json.Linq.JObject.FromObject(result.Value!)["ResponseCode"]! > 0);
        var written = Newtonsoft.Json.Linq.JObject.FromObject(sent!);
        Assert.Equal("Changed", (string?)written["SubTitle"]);
        Assert.Equal("Producer", (string?)written["Producer"]);
        Assert.Equal("Venue", (string?)written["SuitableVenue"]);
        Assert.Null((string?)written["WorkOrigin"]);
        Assert.Equal("New value", (string?)Newtonsoft.Json.Linq.JArray.Parse((string)written["CoreValuesJson"]!)[0]["text"]);
        Assert.Equal(id > 0 ? "[]" : null, (string?)written["RolesJson"]);
        Assert.Equal(id > 0 ? detail.Director : "Keep director", (string?)written["Director"]);
        Assert.Equal(id > 0 ? detail.Performers : "Keep performers", (string?)written["Performers"]);
        Assert.Equal(new[] { 1, 2, 5 }, written["CategoryIdsJson"]!.ToObject<int[]>());
        Assert.Equal(id > 0 ? detail.PosterUrl : null, (string?)written["PosterUrl"]);
    }

    [Theory]
    [InlineData("core-null")]
    [InlineData("role-null")]
    [InlineData("both-null")]
    [InlineData("both-empty")]
    [InlineData("nonempty")]
    [InlineData("clear-add")]
    [InlineData("unchanged")]
    [InlineData("create-null")]
    [InlineData("create-empty")]
    public async Task CmsContentReplacementDistinguishesExplicitClearFromUntouchedEmpty(string mode)
    {
        const string originalValues = "[{\"text\":\"Legacy\",\"icon\":\"fa fa-heart\",\"extra\":1},{\"icon\":\"fa-unknown\"}]";
        const string originalRoles = "{broken";
        var detail = new Response.ShowDto
        {
            ShowID = 7, Status = "DRAFT", CoreValuesJson = originalValues, RolesJson = originalRoles
        };
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        show.Setup(x => x.GetDetailShowResult(It.IsAny<Request.ShowGetDetail>()))
            .ReturnsAsync(new DataResponsive<Response.ShowGetDetail>().returnData(new() { ShowInfo = detail }, EResponseCode.SUCCESS));
        object? sent = null;
        show.Setup(x => x.UpdateShow(It.IsAny<Request.ShowUpdate>())).Callback<Request.ShowUpdate>(r => sent = r)
            .ReturnsAsync(new DataResponsive().returnData(EResponseCode.SUCCESS));
        show.Setup(x => x.InsertShow(It.IsAny<Request.ShowInsert>())).Callback<Request.ShowInsert>(r => sent = r)
            .ReturnsAsync(new DataResponsive<Response.ShowInsert>().returnData(EResponseCode.SUCCESS));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ImageUrlOptions:ImageRootUrl"] = ContentSecurityTests.Root
        }).Build();
        using var services = new ServiceCollection().AddSingleton<IConfiguration>(config).BuildServiceProvider();
        var http = new DefaultHttpContext
        {
            RequestServices = services,
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("UserData", JsonConvert.SerializeObject(new Users { UserID = 7, Username = "editor" }))
            }, "test"))
        };
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        var controller = new CmsShowController(show.Object, Mock.Of<IMediaClient>(MockBehavior.Strict), Mock.Of<ICategoryClient>())
        {
            ControllerContext = new() { HttpContext = http }
        };
        var create = mode.StartsWith("create-");
        var input = new SaveShowModel
        {
            ShowID = create ? 0 : 7, ShowName = "Show", CategoryIdsJson = new() { 1 },
            CoreValuesChanged = mode is "core-null" or "both-null" or "both-empty" or "nonempty" or "clear-add",
            RolesChanged = mode is "role-null" or "both-null" or "both-empty" or "nonempty" or "clear-add"
        };
        if (mode is "both-empty" or "create-empty" or "unchanged")
        {
            input.CoreValues = new();
            input.Roles = new();
        }
        if (mode == "clear-add")
        {
            var cleared = Assert.IsType<JsonResult>(await controller.UpdateShow(input));
            Assert.True(Assert.IsType<DataResponsive>(cleared.Value).ResponseCode > 0);
            var clearPayload = Newtonsoft.Json.Linq.JObject.FromObject(sent!);
            Assert.Equal("[]", (string?)clearPayload["CoreValuesJson"]);
            Assert.Equal("[]", (string?)clearPayload["RolesJson"]);
            detail.CoreValuesJson = "[]";
            detail.RolesJson = "[]";
        }
        if (mode is "nonempty" or "clear-add")
        {
            input.CoreValues = new() { new() { Text = "Second", Icon = "fa-unknown" }, new() { Text = "First", Icon = "fa fa-heart" } };
            input.Roles = new() { new() { Icon = "fa-user-tie", Title = "Second", Content = "B" }, new() { Icon = "fa-unknown", Title = "First", Content = "A" } };
        }
        var result = Assert.IsType<JsonResult>(create ? await controller.InsertShow(input) : await controller.UpdateShow(input));
        Assert.True((int)Newtonsoft.Json.Linq.JObject.FromObject(result.Value!)["ResponseCode"]! > 0);
        var payload = Newtonsoft.Json.Linq.JObject.FromObject(sent!);
        if (mode is "nonempty" or "clear-add")
        {
            Assert.Equal("[{\"text\":\"Second\",\"icon\":\"fa-unknown\"},{\"text\":\"First\",\"icon\":\"fa fa-heart\"}]", (string?)payload["CoreValuesJson"]);
            Assert.Equal("[{\"icon\":\"fa-user-tie\",\"title\":\"Second\",\"content\":\"B\"},{\"icon\":\"fa-unknown\",\"title\":\"First\",\"content\":\"A\"}]", (string?)payload["RolesJson"]);
        }
        else
        {
            Assert.Equal(create ? null : input.CoreValuesChanged ? "[]" : originalValues, (string?)payload["CoreValuesJson"]);
            Assert.Equal(create ? null : input.RolesChanged ? "[]" : originalRoles, (string?)payload["RolesJson"]);
        }
    }

    [Fact]
    public async Task InvalidListAudienceNeverReachesDao()
    {
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var service = new ShowService(dao.Object, Mock.Of<IMediaClient>());
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, (await service.GetListShow(new() { Audience = new string('A', 101) })).ResponseCode);
        dao.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(100)]
    public async Task DetailAudienceReachesClientWithoutTruncation(int? length)
    {
        Config.configuration = new ConfigurationBuilder().Build();
        var audience = length.HasValue ? new string('A', length.Value) : null;
        var dao = new Mock<IShowDAO>();
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>())).Returns(new GetShowByIdResponse { ResponseCode = 1, ShowInfo = new() { ShowID = 7, TargetAudience = audience } });
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).GetDetailShow(new() { ShowID = 7 });
        Assert.True(result.ResponseCode > 0);
        Assert.Equal(audience, result.Data.ShowInfo.Audience);
        using var http = new HttpClient(new ReplyHandler(JsonConvert.SerializeObject(result), 200));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["APIClient:TicketAPIsAdmin"] = "https://admin.test/" }).Build();
        var client = await new ShowClient(http, config).GetDetailShowResult(new() { ShowID = 7 });
        Assert.Equal(audience, client.Data.ShowInfo.Audience);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-7)]
    [InlineData(-99)]
    public async Task ListKeepsEmptySuccessDistinctFromDaoFailure(int code)
    {
        var dao = new Mock<IShowDAO>();
        dao.Setup(x => x.GetShowList(It.IsAny<GetShowListRequest>())).Returns(new GetShowListResponse { ResponseCode = code, ResponseMessage = "dependency" });
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).GetListShow(new());
        Assert.Equal(code, result.ResponseCode);
        Assert.Equal("dependency", result.Description);
        if (code > 0)
        {
            Assert.Empty(result.Data.Shows);
        }
        else
        {
            Assert.Null(result.Data);
        }
    }

    [Theory]
    [InlineData("DRAFT", true)]
    [InlineData("READY", true)]
    [InlineData("CLOSED", true)]
    [InlineData("UPCOMING", false)]
    [InlineData("ON_SALE", false)]
    [InlineData("RUNNING", false)]
    [InlineData("ENDED", false)]
    [InlineData("UNKNOWN", false)]
    [InlineData(null, false)]
    public async Task ListPreservesRawStatusWithoutOfferingLegacyChoicesOrEstimatedFields(string? status, bool canonical)
    {
        var dao = new Mock<IShowDAO>();
        dao.Setup(x => x.GetShowList(It.IsAny<GetShowListRequest>())).Returns(new GetShowListResponse
        {
            ResponseCode = 1, TotalRecords = 1,
            Shows = new() { new() { ShowID = 7, Status = status!, Duration = 90, ExpectedStartDate = new(2026, 9, 1) } }
        });
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).GetListShow(new());
        Assert.True(result.ResponseCode > 0);
        Assert.Equal(status, Assert.Single(result.Data.Shows).Status);
        var json = Newtonsoft.Json.Linq.JObject.FromObject(result.Data.Shows.Single());
        Assert.Null(json["Duration"]);
        Assert.Null(json["ExpectedStartDate"]);
        Assert.Null(json["ExpectedEndDate"]);
        using var http = new HttpClient(new ReplyHandler(JsonConvert.SerializeObject(result), 200));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["APIClient:TicketAPIsAdmin"] = "https://admin.test/" }).Build();
        var clientResult = await new ShowClient(http, config).GetListShowResult(new());
        Assert.Equal(status, Assert.Single(clientResult.Data.Shows).Status);
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = new DefaultHttpContext { Session = Mock.Of<ISession>() } });
        var item = new Microsoft.AspNetCore.Razor.Hosting.RazorCompiledItemLoader().LoadItems(typeof(CmsShowController).Assembly)
            .Single(x => x.Identifier == "/Views/Show/ShowGetList.cshtml");
        var page = (Microsoft.AspNetCore.Mvc.Razor.RazorPage<Response.ShowGetList>)Activator.CreateInstance(item.Type)!;
        using var writer = new StringWriter();
        var viewData = new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary<Response.ShowGetList>(
            new EmptyModelMetadataProvider(), new ModelStateDictionary()) { Model = clientResult.Data };
        viewData["PageIndex"] = 1;
        viewData["PageSize"] = 20;
        page.ViewData = viewData;
        page.HtmlEncoder = System.Text.Encodings.Web.HtmlEncoder.Default;
        page.ViewContext = new Microsoft.AspNetCore.Mvc.Rendering.ViewContext { Writer = writer, ViewData = viewData };
        await page.ExecuteAsync();
        var html = WebUtility.HtmlDecode(writer.ToString());
        Assert.DoesNotContain("ExpectedStartDate", html);
        Assert.DoesNotContain("show-expected-date", html);
        Assert.DoesNotContain("Th\u1eddi l\u01b0\u1ee3ng", html);
        foreach (var legacy in new[] { "UPCOMING", "ON_SALE", "RUNNING", "ENDED" })
        {
            Assert.DoesNotContain("value=\"" + legacy + "\"", html);
        }
        if (!canonical)
        {
            Assert.Contains("Tr\u1ea1ng th\u00e1i \u0111\u00e3 l\u01b0u: " + status, html);
            Assert.DoesNotContain("data-status-mode=\"list\"", html);
        }
    }

    [Fact]
    public async Task DetailPreservesLegacyStatusAndDropsEstimatedReadFields()
    {
        Config.configuration = new ConfigurationBuilder().Build();
        var dao = new Mock<IShowDAO>();
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>())).Returns(new GetShowByIdResponse
        {
            ResponseCode = 1, ShowInfo = new() { ShowID = 7, Status = "ENDED", Duration = 90,
                ExpectedStartDate = new(2026, 9, 1), ExpectedEndDate = new(2026, 9, 2), OpenDate = new(2026, 8, 1) }
        });
        var result = await new ShowService(dao.Object, Mock.Of<IMediaClient>()).GetDetailShow(new() { ShowID = 7 });
        Assert.True(result.ResponseCode > 0);
        Assert.Equal("ENDED", result.Data.ShowInfo.Status);
        Assert.Equal(new DateTime(2026, 8, 1), result.Data.ShowInfo.OpenDate);
        var json = Newtonsoft.Json.Linq.JObject.FromObject(result.Data.ShowInfo);
        Assert.Null(json["Duration"]);
        Assert.Null(json["ExpectedStartDate"]);
        Assert.Null(json["ExpectedEndDate"]);
    }

    [Theory]
    [InlineData("InsertShow", true, false, true)]
    [InlineData("InsertShow", false, true, false)]
    [InlineData("UpdateShow", false, true, true)]
    [InlineData("UpdateShow", true, false, false)]
    public void SaveEndpointsUseOnlyTheirOwnPermission(string endpoint, bool insert, bool update, bool allowed)
    {
        var attribute = Assert.Single(typeof(CmsShowController).GetMethod(endpoint)!.GetCustomAttributes(typeof(AllowPermissionAttribute), true).Cast<AllowPermissionAttribute>());
        var required = Assert.IsType<string[]>(attribute.Arguments![1]);
        Assert.Equal(new[] { endpoint == "InsertShow" ? "IsInsert" : "IsUpdate" }, required);
        var users = new Mock<IUsersDAO>();
        var user = new Users { UserID = 7, Status = true };
        users.Setup(x => x.SelectByUserID(7)).Returns(user);
        var functions = new Mock<IFunctionsDAO>();
        functions.Setup(x => x.GetFunctionByActionName("ShowManager")).Returns(new Functions { FunctionID = 1 });
        var roles = new Mock<IUserRoleDAO>();
        roles.Setup(x => x.CheckPermission(7, "ShowManager")).Returns(new UserFunction { FunctionID = 1, IsGrant = true, IsInsert = insert, IsUpdate = update });
        using var services = new ServiceCollection().AddSingleton(users.Object).AddSingleton(functions.Object).AddSingleton(roles.Object).BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = services, Session = Mock.Of<ISession>(), User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("UserData", JsonConvert.SerializeObject(user)) }, "test")) };
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        var context = new AuthorizationFilterContext(new ActionContext(http, new RouteData(), new ActionDescriptor()), new List<IFilterMetadata>());
        new AllowPermissionFilter("ShowManager", required).OnAuthorization(context);
        Assert.Equal(allowed, context.Result == null);
    }

    [Fact]
    public async Task InsertRouteCannotUpdateAndUpdateRouteCannotCreate()
    {
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var controller = new CmsShowController(show.Object, media.Object, Mock.Of<ICategoryClient>());
        Assert.IsType<BadRequestResult>(await controller.InsertShow(new() { ShowID = 7 }));
        Assert.IsType<BadRequestResult>(await controller.UpdateShow(new() { ShowID = 0 }));
        show.VerifyNoOtherCalls(); media.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task FailedUpdateLookupStopsBeforeUpload()
    {
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        show.Setup(x => x.GetDetailShowResult(It.IsAny<Request.ShowGetDetail>())).ReturnsAsync(new DataResponsive<Response.ShowGetDetail>().returnData(-7, "dependency"));
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        using var services = new ServiceCollection().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build()).BuildServiceProvider();
        var controller = new CmsShowController(show.Object, media.Object, Mock.Of<ICategoryClient>()) { ControllerContext = new() { HttpContext = new DefaultHttpContext { RequestServices = services } } };
        var result = Assert.IsType<JsonResult>(await controller.UpdateShow(new() { ShowID = 7, ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, AvatarImage = new FormFile(Stream.Null, 0, 1, "avatar", "image.png") }));
        Assert.Equal(-7, Assert.IsType<DataResponsive<Response.ShowGetDetail>>(result.Value).ResponseCode);
        media.VerifyNoOtherCalls();
        show.Verify(x => x.UpdateShow(It.IsAny<Request.ShowUpdate>()), Times.Never());
    }

    [Theory]
    [InlineData("missingCode")]
    [InlineData("failure")]
    [InlineData("missing")]
    [InlineData("exception")]
    public async Task FailedUploadStopsBeforeShowWrite(string mode)
    {
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var upload = media.Setup(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()));
        if (mode == "exception")
        {
            upload.ThrowsAsync(new HttpRequestException("offline"));
        }
        else
        {
            upload.ReturnsAsync(mode == "missing" ? null! : new[] { new DataResponsive().returnData(EResponseCode.FAIL) });
        }
        using var services = new ServiceCollection().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build()).BuildServiceProvider();
        var controller = new CmsShowController(show.Object, media.Object, Mock.Of<ICategoryClient>()) { ControllerContext = new() { HttpContext = new DefaultHttpContext { RequestServices = services } } };
        var result = Assert.IsType<JsonResult>(await controller.InsertShow(new() { ShowCode = mode == "missingCode" ? null : "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, AvatarImage = new FormFile(Stream.Null, 0, 1, "avatar", "image.png") }));
        Assert.True(Assert.IsType<DataResponsive>(result.Value).ResponseCode < 0);
        show.VerifyNoOtherCalls();
        media.Verify(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()), mode == "missingCode" ? Times.Never() : Times.Once());
        media.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("{\"ResponseCode\":1,\"Data\":{\"Shows\":[],\"TotalRecords\":0}}", 200, true)]
    [InlineData("{\"ResponseCode\":-7,\"Description\":\"dependency\"}", 200, false)]
    [InlineData("{\"ResponseCode\":1,\"Data\":null}", 200, false)]
    [InlineData("unavailable", 503, false)]
    [InlineData("invalid json", 200, false)]
    public async Task ClientDoesNotConvertApiFailuresToEmptySuccess(string body, int status, bool success)
    {
        using var http = new HttpClient(new ReplyHandler(body, status));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["APIClient:TicketAPIsAdmin"] = "https://admin.test/" }).Build();
        var result = await new ShowClient(http, config).GetListShowResult(new());
        Assert.Equal(success, result.ResponseCode > 0);
        if (success)
        {
            Assert.Empty(result.Data.Shows);
        }
        else
        {
            Assert.Null(result.Data);
        }
    }

    [Fact]
    public async Task AvailableShowClientRequestsReadyOnly()
    {
        var handler = new ReplyHandler("{\"ResponseCode\":1,\"Data\":{\"Shows\":[]}}", 200);
        using var http = new HttpClient(handler);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["APIClient:TicketAPIsAdmin"] = "https://admin.test/" }).Build();
        Assert.Empty(await new ShowClient(http, config).GetListShowAvailable());
        Assert.Equal(new[] { "READY" }, handler.Requests
            .Select(body => (string)Newtonsoft.Json.Linq.JObject.Parse(body)["Status"]!).OrderBy(x => x).ToArray());
    }

    private sealed class ReplyHandler(string body, int status) : HttpMessageHandler
    {
        public System.Collections.Concurrent.ConcurrentBag<string> Requests { get; } = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            return new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent(body) };
        }
    }

    [Fact]
    public async Task UnknownWriteFailureRetainsNewUploads()
    {
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        show.Setup(x => x.InsertShow(It.Is<Request.ShowInsert>(r => r.AvatarUrl == ContentSecurityTests.Root + "Shows/S1/avatar.png" && r.Status == "DRAFT")))
            .ReturnsAsync(new DataResponsive<Response.ShowInsert>().returnData(-7, "write failed"));
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        media.Setup(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()))
            .ReturnsAsync(new[] { new DataResponsive().returnData(EResponseCode.SUCCESS, thongTinMoRong: ContentSecurityTests.Root + "Shows/S1/avatar.png") });
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ImageUrlOptions:ImageRootUrl"] = ContentSecurityTests.Root }).Build();
        using var services = new ServiceCollection().AddSingleton<IConfiguration>(config).BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = services };
        http.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("UserData", JsonConvert.SerializeObject(new Users { UserID = 7, Username = "editor" })) }, "test"));
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        var controller = new CmsShowController(show.Object, media.Object, Mock.Of<ICategoryClient>()) { ControllerContext = new() { HttpContext = http } };
        var result = Assert.IsType<JsonResult>(await controller.InsertShow(new() { ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, AvatarImage = new FormFile(Stream.Null, 0, 1, "avatar", "image.png") }));
        Assert.Equal(-7, Assert.IsType<DataResponsive<Response.ShowInsert>>(result.Value).ResponseCode);
        media.Verify(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()), Times.Once);
        media.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ReadOnlyDetailAndDependencyFailureAreNotBlankEditableForms()
    {
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        show.Setup(x => x.GetDetailShowResult(It.IsAny<Request.ShowGetDetail>())).ReturnsAsync(new DataResponsive<Response.ShowGetDetail>().returnData(new Response.ShowGetDetail { ShowInfo = new() { ShowID = 7, Status = "READY" } }, EResponseCode.SUCCESS));
        show.Setup(x => x.GetCategoryListResult()).ReturnsAsync(new DataResponsive<List<Response.CategoryDto>>().returnData(ShowFormTests.CategoryList(), EResponseCode.SUCCESS));
        var controller = new CmsShowController(show.Object, Mock.Of<IMediaClient>(), Mock.Of<ICategoryClient>());
        var view = Assert.IsType<PartialViewResult>(await controller.ShowGetDetails(new() { ShowID = 7 }));
        Assert.Equal(true, view.ViewData["Readonly"]);
        show.Setup(x => x.GetDetailShowResult(It.IsAny<Request.ShowGetDetail>())).ReturnsAsync(new DataResponsive<Response.ShowGetDetail>().returnData(-7, "offline"));
        Assert.Equal(502, Assert.IsType<ObjectResult>(await controller.ShowEdit(new() { ShowID = 7 })).StatusCode);
    }
}
