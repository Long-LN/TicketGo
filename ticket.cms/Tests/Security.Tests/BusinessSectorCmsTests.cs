using System.Security.Claims;
using APIClient.Ticket.Admin.IAPIClient;
using CMS.Helpers;
using Lib.Utils;
using Lib.Utils.InternalAuth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Model.Admin;
using Moq;
using Xunit;
using Controller = CMS.Controllers.BusinessSectorController;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace Security.Tests;

public sealed class BusinessSectorCmsTests
{
    private const string Key = "test-only-123456789012345678901234";
    [Fact]
    public async Task InsertMapsFieldsAndSignsServerIdentity()
    {
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        Request.BusinessSectorInsert? captured = null;
        string? assertion = null;
        client.Setup(x => x.BusinessSector_Insert(It.IsAny<Request.BusinessSectorInsert>(), It.IsAny<string>()))
            .Callback<Request.BusinessSectorInsert, string>((request, actor) => { captured = request; assertion = actor; })
            .ReturnsAsync(new DataResponsive<Response.BusinessSectorInsert>().returnData(
                new Response.BusinessSectorInsert { NewSectorId = 4 }, 1));
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            { new Claim("UserData", "{\"UserID\":7,\"Username\":\"editor\"}") }, "test"))
        };
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        var controller = Create(client.Object);
        var result = Assert.IsType<JsonResult>(await controller.Insert(new BusinessSectorInsert_RequestData
        { Title = "Lĩnh vực", Position = 4, Description = "Mô tả", LinkCta = "/chi-tiet", Icon = ContentSecurityTests.Root + "BusinessSector/a.png" }));
        Assert.Equal(4, Assert.IsType<DataResponsive<Response.BusinessSectorInsert>>(result.Value).Data.NewSectorId);
        Assert.Equal(4, captured!.Position);
        Assert.Equal("Lĩnh vực", captured.Title);
        Assert.Equal("Mô tả", captured.Description);
        Assert.Equal("/chi-tiet", captured.LinkCta);
        Assert.Equal(ContentSecurityTests.Root + "BusinessSector/a.png", captured.Icon);
        Assert.True(CmsActorAssertion.TryValidate(Key, assertion, "BusinessSector_Insert", DateTimeOffset.UtcNow, out var username));
        Assert.Equal("editor", username);
        client.VerifyAll();
    }

    [Fact]
    public async Task InvalidInputDoesNotCallApi()
    {
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        var controller = Create(client.Object);
        controller.ModelState.AddModelError("Title", "Tiêu đề quá dài");
        Assert.IsType<JsonResult>(await controller.Insert(new BusinessSectorInsert_RequestData()));
        client.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ListMapsPaginationAndReturnsApiEnvelope()
    {
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        var expected = new DataResponsive<Response.BusinessSectorGetList>().returnData(
            new Response.BusinessSectorGetList { TotalRecords = 7 }, 1);
        client.Setup(x => x.BusinessSector_GetList(It.Is<Request.BusinessSectorGetList>(r =>
            r.Status == "ALL" && r.PageIndex == 2 && r.PageSize == 5))).ReturnsAsync(expected);
        var result = Assert.IsType<JsonResult>(await Create(client.Object).GetList(new BusinessSectorGetList_RequestData
        { Status = "ALL", PageIndex = 2, PageSize = 5 }));
        Assert.Same(expected, result.Value);
        client.VerifyAll();
    }

    [Fact]
    public async Task DetailReturnsStoredFieldsForEdit()
    {
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        var expected = new DataResponsive<Response.BusinessSectorGetById>().returnData(
            new Response.BusinessSectorGetById { SectorInfo = new Response.BusinessSectorInfo
            { SectorId = 6, Title = "Lĩnh vực", Icon = ContentSecurityTests.Root + "BusinessSector/a.png" } }, 1);
        client.Setup(x => x.BusinessSector_GetById(It.Is<Request.BusinessSectorGetById>(r => r.SectorId == 6)))
            .ReturnsAsync(expected);
        var result = Assert.IsType<JsonResult>(await Create(client.Object).GetDetail(
            new BusinessSectorGetById_RequestData { SectorId = 6 }));
        Assert.Same(expected, result.Value);
        client.VerifyAll();
    }

    [Fact]
    public async Task UpdatePreservesIdImageFieldsAndSignedActor()
    {
        ConfigureActor();
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        Request.BusinessSectorUpdate? captured = null;
        string? assertion = null;
        client.Setup(x => x.BusinessSector_Update(It.IsAny<Request.BusinessSectorUpdate>(), It.IsAny<string>()))
            .Callback<Request.BusinessSectorUpdate, string>((request, actor) => { captured = request; assertion = actor; })
            .ReturnsAsync(new DataResponsive().returnData(-3, "Vị trí bị trùng"));
        var result = Assert.IsType<JsonResult>(await Create(client.Object).Update(new BusinessSectorUpdate_RequestData
        { SectorId = 6, Position = 2, Title = "Lĩnh vực mới", Description = "Mô tả", LinkCta = "/moi",
            Icon = ContentSecurityTests.Root + "BusinessSector/a.png" }));
        Assert.Equal(-3, Assert.IsType<DataResponsive>(result.Value).ResponseCode);
        Assert.Equal(6, captured!.SectorId);
        Assert.Equal(2, captured.Position);
        Assert.Equal("Lĩnh vực mới", captured.Title);
        Assert.Equal(ContentSecurityTests.Root + "BusinessSector/a.png", captured.Icon);
        Assert.True(CmsActorAssertion.TryValidate(Key, assertion, "BusinessSector_Update", DateTimeOffset.UtcNow, out var username));
        Assert.Equal("editor", username);
        client.VerifyAll();
    }

    [Fact]
    public async Task DeletePassesIdAndSignedActor()
    {
        ConfigureActor();
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        string? assertion = null;
        client.Setup(x => x.BusinessSector_Delete(It.Is<Request.BusinessSectorDelete>(r => r.SectorId == 6), It.IsAny<string>()))
            .Callback<Request.BusinessSectorDelete, string>((_, actor) => assertion = actor)
            .ReturnsAsync(new DataResponsive().returnData(1));
        var result = Assert.IsType<JsonResult>(await Create(client.Object).Delete(
            new BusinessSectorDelete_RequestData { SectorId = 6 }));
        Assert.Equal(1, Assert.IsType<DataResponsive>(result.Value).ResponseCode);
        Assert.True(CmsActorAssertion.TryValidate(Key, assertion, "BusinessSector_Delete", DateTimeOffset.UtcNow, out var username));
        Assert.Equal("editor", username);
        client.VerifyAll();
    }

    [Theory]
    [InlineData("Update", "IsUpdate")]
    [InlineData("Delete", "IsDelete")]
    public void MutationsRequireCorrectPermissionAndCsrf(string action, string permissionName)
    {
        var method = typeof(Controller).GetMethod(action)!;
        Assert.Single(method.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true));
        Assert.Single(method.GetCustomAttributes(typeof(ValidateAntiForgeryTokenAttribute), true));
        var permission = Assert.IsType<AllowPermissionAttribute>(Assert.Single(
            method.GetCustomAttributes(typeof(AllowPermissionAttribute), true)));
        Assert.Equal("BusinessSectorManage", permission.Arguments![0]);
        Assert.Equal(permissionName, Assert.Single((string[])permission.Arguments[1]));
    }

    [Fact]
    public void CmsInsertRequiresLoginPermissionAndCsrf()
    {
        var insert = typeof(Controller).GetMethod(nameof(Controller.Insert))!;
        Assert.Single(insert.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true));
        Assert.Single(insert.GetCustomAttributes(typeof(ValidateAntiForgeryTokenAttribute), true));
        var permission = Assert.IsType<AllowPermissionAttribute>(Assert.Single(insert.GetCustomAttributes(typeof(AllowPermissionAttribute), true)));
        Assert.Equal("BusinessSectorManage", permission.Arguments![0]);
        Assert.Equal("IsInsert", Assert.Single((string[])permission.Arguments[1]));
    }

    private static Controller Create(ISystemManageClient client) => new(client,
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["InternalApi:SiteServiceActorSigningKey"] = Key }).Build());

    private static void ConfigureActor()
    {
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            { new Claim("UserData", "{\"UserID\":7,\"Username\":\"editor\"}") }, "test"))
        };
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
    }
}
