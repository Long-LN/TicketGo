using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using APIClient.Ticket.Admin.APIClient;
using APIs.Admin.Controllers;
using APIs.Admin.Helpers;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Helper;
using Lib.Utils.InternalAuth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Model.Admin;
using Moq;
using Service.Admin.Service;
using Xunit;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;

namespace Security.Tests;

public sealed class BusinessSectorApiTests
{
    private const string TestKey = "test-only-123456789012345678901234";
    private static bool Valid(object value) => Validator.TryValidateObject(value,
        new ValidationContext(value), new List<ValidationResult>(), true);

    [Theory]
    [InlineData(100, 1, true)]
    [InlineData(100, 10, true)]
    [InlineData(100, null, true)]
    [InlineData(101, 1, false)]
    [InlineData(0, 1, false)]
    [InlineData(10, 0, false)]
    [InlineData(10, 11, false)]
    public void ValidatesTitleAndPosition(int titleLength, int? position, bool expected)
    {
        Assert.Equal(expected, Valid(new BusinessSectorInsert_RequestData
        { Title = new string('a', titleLength), Position = position }));
        Assert.Equal(expected, Valid(new BusinessSectorUpdate_RequestData
        { SectorId = 1, Title = new string('a', titleLength), Position = position }));
        Assert.False(Valid(new BusinessSectorInsert_RequestData { Title = "   " }));
    }

    [Theory]
    [InlineData(1, 20, "ALL", true)]
    [InlineData(2, 100, "HIDDEN", true)]
    [InlineData(1, 1, "ACTIVE", true)]
    [InlineData(0, 20, "ALL", false)]
    [InlineData(1, 0, "ALL", false)]
    [InlineData(1, 101, "ALL", false)]
    [InlineData(1, 20, "INVALID", false)]
    public void ValidatesPaginationAndStatus(int page, int size, string status, bool expected) =>
        Assert.Equal(expected, Valid(new BusinessSectorGetList_RequestData
        { PageIndex = page, PageSize = size, Status = status }));

    [Theory]
    [InlineData("/linh-vuc/chi-tiet", true)]
    [InlineData("https://example.test/chi-tiet", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("http://example.test", false)]
    [InlineData("//example.test", false)]
    [InlineData("/\\example.test", false)]
    [InlineData("/%5cexample.test", false)]
    [InlineData("/%2fexample.test", false)]
    [InlineData("https://user@example.test", false)]
    public void ValidatesCta(string link, bool expected) =>
        Assert.Equal(expected, Valid(new BusinessSectorInsert_RequestData { Title = "Lĩnh vực", LinkCta = link }));

    [Fact]
    public void AllEndpointsRequireInternalKeyAndMutationsRequireActor()
    {
        Assert.Single(typeof(BusinessSectorController).GetCustomAttributes(typeof(CmsInternalApiKeyAttribute), true));
        foreach (var action in new[] { "Insert", "Update", "Delete" })
        {
            var method = typeof(BusinessSectorController).GetMethod("BusinessSector_" + action)!;
            var attribute = Assert.Single(method.GetCustomAttributes(typeof(CmsActorAttribute), true));
            Assert.Equal(method.Name, Assert.Single(((CmsActorAttribute)attribute).Arguments!));
        }
        Assert.Null(typeof(BusinessSectorInsert_RequestData).GetProperty("CreatedBy"));
        Assert.Null(typeof(BusinessSectorUpdate_RequestData).GetProperty("UpdatedBy"));
        Assert.Null(typeof(BusinessSectorDelete_RequestData).GetProperty("DeletedBy"));
        Assert.Null(typeof(BusinessSectorUpdate_RequestData).GetProperty("Status"));
        Assert.False(Valid(new BusinessSectorGetById_RequestData()));
        Assert.False(Valid(new BusinessSectorDelete_RequestData()));
    }

    [Fact]
    public async Task MutationUsesVerifiedActorAndRejectsAssertionForOtherAction()
    {
        var http = new DefaultHttpContext();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["InternalApi:SiteServiceActorSigningKey"] = TestKey }).Build();
        var context = new AuthorizationFilterContext(
            new ActionContext(http, new RouteData(), new ActionDescriptor()), new List<IFilterMetadata>());
        var filter = new CmsActorFilter("BusinessSector_Insert", config);
        foreach (var action in new[] { "", "BusinessSector_Delete", "SiteService_Insert" })
        {
            http.Request.Headers[CmsActorAssertion.HeaderName] = action == "" ? "" :
                CmsActorAssertion.Create(TestKey, 1, "editor", action, DateTimeOffset.UtcNow);
            context.Result = null;
            filter.OnAuthorization(context);
            Assert.IsType<UnauthorizedResult>(context.Result);
        }
        http.Request.Headers[CmsActorAssertion.HeaderName] = CmsActorAssertion.Create(
            TestKey, 1, "editor", "BusinessSector_Insert", DateTimeOffset.UtcNow);
        context.Result = null;
        filter.OnAuthorization(context);
        Assert.Null(context.Result);

        var dao = new Mock<IBusinessSectorDAO>(MockBehavior.Strict);
        dao.Setup(x => x.Insert(It.Is<BusinessSectorSaveRequest>(r => r.AuditUser == "editor"
            && r.Title == "Lĩnh vực" && r.Position == 3)))
            .Returns(new BusinessSectorInsertResult { NewSectorId = 8, ResponseCode = 1, ResponseMessage = "OK" });
        var controller = new BusinessSectorController(CreateService(dao.Object))
        { ControllerContext = new ControllerContext { HttpContext = http } };
        var result = await controller.BusinessSector_Insert(new BusinessSectorInsert_RequestData
        { Title = " Lĩnh vực ", Position = 3 });
        Assert.Equal(1, result.ResponseCode);
        Assert.Equal(8, result.Data.NewSectorId);
        dao.VerifyAll();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ListPreservesTotalOnEmptyPageAndResolvesMedia(bool hasRows)
    {
        var dao = new Mock<IBusinessSectorDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetList(It.Is<BusinessSectorListRequest>(r => r.Keyword == "lĩnh vực"
            && r.Status == null && r.PageIndex == 2 && r.PageSize == 5)))
            .Returns(new BusinessSectorListResult
            {
                TotalRecords = 6,
                Sectors = hasRows ? new() { new() { SectorId = 6, Position = 6,
                    Icon = "BusinessSector/icon.png", Title = "Lĩnh vực", Status = "ACTIVE" } } : new()
            });
        var result = await CreateService(dao.Object).GetList(new BusinessSectorGetList_RequestData
        { Keyword = " lĩnh vực ", Status = "ALL", PageIndex = 2, PageSize = 5 });
        Assert.Equal(1, result.ResponseCode);
        Assert.Equal(6, result.Data.TotalRecords);
        if (hasRows)
            Assert.Equal(ContentSecurityTests.Root + "BusinessSector/icon.png", Assert.Single(result.Data.Sectors).Icon);
        else Assert.Empty(result.Data.Sectors);
        dao.VerifyAll();
    }

    [Fact]
    public async Task MissingDetailAndMutationFailuresPreserveResultCodes()
    {
        var dao = new Mock<IBusinessSectorDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetById(9)).Returns((BusinessSectorDto?)null);
        dao.Setup(x => x.Update(It.Is<BusinessSectorSaveRequest>(r => r.SectorId == 9 && r.Position == 2
            && r.AuditUser == "editor" && r.Icon == ContentSecurityTests.Root + "BusinessSector/a.png")))
            .Returns(new BaseActionResponse { ResponseCode = -3, ResponseMessage = "Vị trí bị trùng" });
        dao.Setup(x => x.Delete(9, "editor"))
            .Returns(new BaseActionResponse { ResponseCode = -1, ResponseMessage = "Không tồn tại" });
        var service = CreateService(dao.Object);
        Assert.Equal(EResponseCode.DATA_NOT_FOUND.Id,
            (await service.GetById(new BusinessSectorGetById_RequestData { SectorId = 9 })).ResponseCode);
        var update = await service.Update(new BusinessSectorUpdate_RequestData
        { SectorId = 9, Title = "Lĩnh vực", Position = 2, Icon = ContentSecurityTests.Root + "BusinessSector/a.png" }, "editor");
        Assert.Equal(-3, update.ResponseCode);
        Assert.Equal("Vị trí bị trùng", update.Description);
        Assert.Equal(-1, (await service.Delete(new BusinessSectorDelete_RequestData { SectorId = 9 }, "editor")).ResponseCode);
        dao.VerifyAll();
    }

    [Theory]
    [InlineData("https://evil.test/media/BusinessSector/a.png")]
    [InlineData(ContentSecurityTests.Root + "BusinessSector/a.svg")]
    [InlineData(ContentSecurityTests.Root + "SiteService/a.png")]
    [InlineData(ContentSecurityTests.Root + "BusinessSector/../a.png")]
    [InlineData(ContentSecurityTests.Root + "BusinessSector/a.png?download=1")]
    [InlineData("icon-theater-masks")]
    [InlineData("BusinessSector/a.png")]
    [InlineData("data:image/png;base64,abc")]
    public async Task RejectsInvalidIconsWithoutWriting(string icon)
    {
        var dao = new Mock<IBusinessSectorDAO>(MockBehavior.Strict);
        var service = CreateService(dao.Object);
        Assert.NotEqual(1, (await service.Insert(new BusinessSectorInsert_RequestData
        { Title = "Lĩnh vực", Icon = icon }, "editor")).ResponseCode);
        Assert.NotEqual(1, (await service.Update(new BusinessSectorUpdate_RequestData
        { SectorId = 1, Title = "Lĩnh vực", Icon = icon }, "editor")).ResponseCode);
        dao.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ClientKeepsEnvelopeAndSendsActorOnlyInHeader()
    {
        using var handler = new RecordingHandler();
        using var http = new HttpClient(handler);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["APIClient:TicketAPIsAdmin"] = "https://admin-api.test/", ["InternalApi:BannerMutationKey"] = TestKey }).Build();
        var client = new SystemManageClient(http, config);
        var response = await client.BusinessSector_Insert(new Request.BusinessSectorInsert
        { Title = "Lĩnh vực", Position = 3 }, "signed-actor");
        Assert.Equal(8, response.Data.NewSectorId);
        Assert.Equal("/v1.0/BusinessSector_Insert", handler.Path);
        Assert.Equal(TestKey, handler.Key);
        Assert.Equal("signed-actor", handler.Actor);
        using var body = JsonDocument.Parse(handler.Body);
        Assert.Equal(3, body.RootElement.GetProperty("Position").GetInt32());
        Assert.False(body.RootElement.TryGetProperty("CreatedBy", out _));
        Assert.False(body.RootElement.TryGetProperty("UpdatedBy", out _));
        Assert.False(body.RootElement.TryGetProperty("Status", out _));
    }

    private static BusinessSectorService CreateService(IBusinessSectorDAO dao)
    {
        var options = new Mock<IOptionsMonitor<ImageUrlOptions>>();
        options.SetupGet(x => x.CurrentValue).Returns(new ImageUrlOptions { ImageRootUrl = ContentSecurityTests.Root });
        return new BusinessSectorService(dao, options.Object);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public string? Path, Key, Actor;
        public string Body = "";
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Path = request.RequestUri!.AbsolutePath;
            Key = request.Headers.GetValues("X-Ticket-Banner-Mutation-Key").Single();
            Actor = request.Headers.GetValues(CmsActorAssertion.HeaderName).Single();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent("{\"Status\":true,\"ResponseCode\":1,\"Data\":{\"NewSectorId\":8}}") };
        }
    }
}
