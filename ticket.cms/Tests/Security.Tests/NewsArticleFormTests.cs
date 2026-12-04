using System.Globalization;
using System.Security.Claims;
using APIClient.Ticket.Admin.IAPIClient;
using CMS.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using Moq;
using Xunit;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace Security.Tests;

public class NewsArticleFormTests : IDisposable
{
    private readonly ServiceProvider services;

    public NewsArticleFormTests()
    {
        var collection = new ServiceCollection();
        collection.AddLogging();
        collection.AddControllersWithViews();
        services = collection.BuildServiceProvider();
    }

    public static IEnumerable<object[]> InvalidFields()
    {
        foreach (var update in new[] { false, true })
        {
            foreach (var field in new[] { "Title", "Description", "CategoryID", "ThumbnailUrl", "ContentHTML", "PublishAt" })
            {
                yield return new object[] { update, field, "" };
            }
            foreach (var (field, max) in new[] { ("Title", 300), ("Description", 500), ("ThumbnailUrl", 500),
                ("SubTag", 100), ("Slug", 300), ("SeoTitle", 160), ("SeoDescription", 300), ("SeoKeyword", 500), ("SeoImage", 500) })
            {
                yield return new object[] { update, field, new string('a', max + 1) };
            }
            yield return new object[] { update, "CategoryID", "0" };
            yield return new object[] { update, "CategoryID", "-1" };
            yield return new object[] { update, "CategoryID", "1.5" };
            yield return new object[] { update, "Status", "INVALID" };
        }
    }

    [Theory]
    [MemberData(nameof(InvalidFields))]
    public async Task ServerValidationRejectsInvalidFormBeforeApiCall(bool update, string field, string value)
    {
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        var controller = CreateController(client);
        var form = ValidForm();
        form[field] = value;
        var result = await BindAndSave(controller, form, update);
        Assert.False(controller.ModelState.IsValid);
        Assert.NotEmpty(controller.ModelState[field]!.Errors);
        Assert.Equal(EResponseCode.INPUT_INVALID_DATABASE.Id, Assert.IsType<ResponseData>(result.Value).ResponseCode);
        client.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false, "31/02/2026 10:30:00")]
    [InlineData(true, "31/02/2026 10:30:00")]
    [InlineData(false, "10/14/2026 10:30 AM")]
    [InlineData(true, "10/14/2026 10:30 AM")]
    public async Task InvalidPublishDateStopsBeforeApiCall(bool update, string date)
    {
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        var form = ValidForm();
        form["PublishAt"] = date;
        var result = await BindAndSave(CreateController(client), form, update);
        var response = Assert.IsType<ResponseData>(result.Value);
        Assert.Equal(EResponseCode.INPUT_INVALID_DATABASE.Id, response.ResponseCode);
        Assert.Equal("Ngày đăng không hợp lệ.", response.Description);
        client.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(false, "HIDDEN")]
    [InlineData(true, "ACTIVE")]
    public async Task ValidFormMapsPublishDateActorAndOptionalFields(bool update, string? status)
    {
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        var date = new DateTime(2026, 10, 14, 10, 30, 0);
        client.Setup(x => x.NewsArticle_Insert(It.Is<Request.NewsArticleInsert>(r =>
            r.Title == "Tin tức" && r.Description == "Mô tả" && r.CategoryID == 1 &&
            r.ThumbnailUrl == "/cover.jpg" && r.ContentHTML == "<p>Nội dung</p>" && r.PublishedAt == date &&
            r.Status == (status ?? "ACTIVE") && r.CreatedBy == "editor" && r.SeoImage == "/cover.jpg" &&
            r.SubTag == null && r.Slug == null && r.SeoTitle == null && r.SeoDescription == null && r.SeoKeyword == null)))
            .ReturnsAsync(new DataResponsive<Response.NewsArticleInsert> { ResponseCode = -77, Description = "api-result" });
        client.Setup(x => x.NewsArticle_Update(It.Is<Request.NewsArticleUpdate>(r =>
            r.ArticleID == 7 && r.PublishedAt == date && r.UpdatedBy == "editor" && r.Status == status &&
            r.SeoImage == "/cover.jpg" && r.SubTag == null && r.Slug == null)))
            .ReturnsAsync(new DataResponsive { ResponseCode = -77, Description = "api-result" });
        var controller = CreateController(client);
        controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("UserData", "{\"UserID\":7,\"Username\":\"editor\"}")
        }, "test"));
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = controller.HttpContext });
        var form = ValidForm();
        form["Status"] = status ?? "";
        var result = await BindAndSave(controller, form, update);
        Assert.True(controller.ModelState.IsValid);
        var response = Assert.IsType<ResponseData>(result.Value);
        Assert.Equal(-77, response.ResponseCode);
        Assert.Equal("api-result", response.Description);
        client.Verify(x => x.NewsArticle_Insert(It.IsAny<Request.NewsArticleInsert>()), update ? Times.Never() : Times.Once());
        client.Verify(x => x.NewsArticle_Update(It.IsAny<Request.NewsArticleUpdate>()), update ? Times.Once() : Times.Never());
        client.VerifyNoOtherCalls();
    }

    private CMS.Controllers.SystemManageController CreateController(Mock<ISystemManageClient> client) =>
        new(null!, client.Object, null!, null!)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { RequestServices = services },
                ActionDescriptor = new ControllerActionDescriptor()
            }
        };

    private static Dictionary<string, StringValues> ValidForm() => new()
    {
        ["ArticleID"] = "7", ["Title"] = "Tin tức", ["Description"] = "Mô tả", ["CategoryID"] = "1",
        ["ThumbnailUrl"] = "/cover.jpg", ["ContentHTML"] = "<p>Nội dung</p>", ["PublishAt"] = "14/10/2026 10:30:00",
        ["Status"] = "ACTIVE", ["SubTag"] = "", ["Slug"] = "", ["SeoTitle"] = "",
        ["SeoDescription"] = "", ["SeoKeyword"] = "", ["SeoImage"] = ""
    };

    private static async Task<JsonResult> BindAndSave(CMS.Controllers.SystemManageController controller,
        Dictionary<string, StringValues> form, bool update)
    {
        var values = new FormValueProvider(BindingSource.Form, new FormCollection(form), CultureInfo.InvariantCulture);
        if (update)
        {
            var request = new NewsArticleUpdate_Req();
            await controller.TryUpdateModelAsync(request, "", values);
            return await controller.NewsArticle_Update(request);
        }
        var insert = new NewsArticleInsert_Req();
        await controller.TryUpdateModelAsync(insert, "", values);
        return await controller.NewsArticle_Insert(insert);
    }

    public void Dispose() => services.Dispose();
}
