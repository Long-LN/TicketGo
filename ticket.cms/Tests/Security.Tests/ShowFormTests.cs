using System.Security.Claims;
using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.CDN.IAPIClient;
using CMS.Models;
using DataAccess.AdminAPI.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Newtonsoft.Json;
using Xunit;
using Request = APIClient.Ticket.Admin.Models.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin;

namespace Security.Tests;

public class ShowFormTests
{
    internal static List<Response.CategoryDto> CategoryList()
    {
        return new()
        {
            new() { CategoryID = 1, CategoryName = "Biểu diễn nghệ thuật" },
            new() { CategoryID = 2, CategoryName = "Xiếc" },
            new() { CategoryID = 3, CategoryName = "Nhạc kịch" },
            new() { CategoryID = 4, CategoryName = "Kịch nói" },
            new() { CategoryID = 5, CategoryName = "Ca múa nhạc thiếu nhi" },
            new() { CategoryID = 6, CategoryName = "Nghệ thuật truyền thống" }
        };
    }

    [Theory]
    [InlineData("create")]
    [InlineData("edit")]
    [InlineData("view")]
    public async Task CompiledFormRendersSixOptionsAndPreservesLegacyVisibilityInEveryMode(string mode)
    {
        var builder = Microsoft.AspNetCore.Builder.WebApplication.CreateBuilder(new Microsoft.AspNetCore.Builder.WebApplicationOptions
        {
            ApplicationName = typeof(CMS.Controllers.ShowController).Assembly.GetName().Name,
            EnvironmentName = "Testing"
        });
        builder.Services.AddControllersWithViews().AddApplicationPart(typeof(CMS.Controllers.ShowController).Assembly);
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        await using var app = builder.Build();
        using var scope = app.Services.CreateScope();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider, Session = Mock.Of<ISession>() };
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        var actionContext = new ActionContext(http, new Microsoft.AspNetCore.Routing.RouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());
        var engine = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Mvc.Razor.IRazorViewEngine>();
        var view = engine.GetView(null, "/Views/Show/ShowGetDetails.cshtml", false);
        Assert.True(view.Success);
        var model = new Response.ShowDto
        {
            ShowID = mode == "create" ? 0 : 9, Status = "DRAFT", Director = "Old <director>", Performers = "Old performers",
            CategoryIdsJson = mode == "create" ? new() : new() { 2, 5, 7, 99 }
        };
        var viewData = new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary<Response.ShowDto>(
            new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(), new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary())
        {
            Model = model, ["Categories"] = CategoryList(), ["Readonly"] = mode == "view"
        };
        using var writer = new StringWriter();
        var tempData = new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(http, Mock.Of<Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataProvider>());
        var context = new Microsoft.AspNetCore.Mvc.Rendering.ViewContext(actionContext, view.View, viewData, tempData, writer,
            new Microsoft.AspNetCore.Mvc.ViewFeatures.HtmlHelperOptions());
        await view.View.RenderAsync(context);
        using var document = new AngleSharp.Html.Parser.HtmlParser().ParseDocument(writer.ToString());
        var select = document.QuerySelector("select[name=CategoryIdsJson]")!;
        Assert.NotNull(select);
        Assert.True(select.HasAttribute("multiple"));
        Assert.Equal(mode == "view", select.HasAttribute("disabled"));
        Assert.Equal(new[] { "1", "2", "3", "4", "5", "6" }, select.QuerySelectorAll("option").Select(x => x.GetAttribute("value")));
        Assert.Equal(mode == "create" ? Array.Empty<string>() : new[] { "2", "5" },
            select.QuerySelectorAll("option[selected]").Select(x => x.GetAttribute("value")));
        Assert.Null(document.QuerySelector("input[name=Director], input[name=Performers]"));
        Assert.Equal("false", document.QuerySelector("input[name=CategoriesChanged]")!.GetAttribute("value"));
        foreach (var label in new[] { "Đơn vị sản xuất", "Không gian phù hợp", "Thể loại" })
        {
            Assert.Contains(label, document.Body!.TextContent);
        }
        if (mode != "create")
        {
            Assert.Contains("ID 7, ID 99", document.QuerySelector("#showLegacyCategories")!.TextContent);
        }
        if (mode == "view")
        {
            Assert.Contains(model.Director, document.Body!.TextContent);
            Assert.Contains(model.Performers, document.Body.TextContent);
        }
        else
        {
            Assert.DoesNotContain(model.Director, document.Body!.TextContent);
            Assert.DoesNotContain(model.Performers, document.Body.TextContent);
        }
    }

    [Theory]
    [InlineData("filter")]
    [InlineData("create")]
    [InlineData("edit")]
    [InlineData("view")]
    public async Task AllModesUseOnlySixConfirmedCategoryIds(string mode)
    {
        var categories = CategoryList();
        categories.Add(new() { CategoryID = 7, CategoryName = "Nhạc kịch gia đình / Family Musical" });
        categories.Add(new() { CategoryID = 8, CategoryName = "Ảo thuật & Tạp kỹ" });
        categories.Reverse();
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        show.Setup(x => x.GetCategoryListResult()).ReturnsAsync(
            new DataResponsive<List<Response.CategoryDto>>().returnData(categories, EResponseCode.SUCCESS));
        show.Setup(x => x.GetDetailShowResult(It.IsAny<Request.ShowGetDetail>())).ReturnsAsync(
            new DataResponsive<Response.ShowGetDetail>().returnData(new()
            {
                ShowInfo = new() { ShowID = 9, Status = "DRAFT", CategoryIdsJson = new() { 1, 7, 99 } }
            }, EResponseCode.SUCCESS));
        var controller = new CMS.Controllers.ShowController(show.Object, Mock.Of<IMediaClient>(), Mock.Of<ICategoryClient>());
        var result = mode switch
        {
            "filter" => await controller.ShowManager(),
            "create" => await controller.ShowCreate(),
            "edit" => await controller.ShowEdit(new() { ShowID = 9 }),
            _ => await controller.ShowGetDetails(new() { ShowID = 9 })
        };
        Assert.True(result is ViewResult or PartialViewResult);
        var options = Assert.IsType<List<Response.CategoryDto>>(controller.ViewData["Categories"]);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, options.Select(x => x.CategoryID));
        if (mode is "edit" or "view")
        {
            Assert.Equal(new[] { 1, 7, 99 }, Assert.IsType<Response.ShowDto>(((PartialViewResult)result).Model).CategoryIdsJson);
        }
        show.Verify(x => x.GetCategoryListResult(), Times.Once());
    }

    [Theory]
    [InlineData("failed")]
    [InlineData("nullResponse")]
    [InlineData("nullData")]
    [InlineData("empty")]
    [InlineData("missing")]
    [InlineData("duplicate")]
    [InlineData("wrongMapping")]
    public async Task MissingOrUnconfirmedCategoryMappingNeverOpensAForm(string mode)
    {
        var categories = CategoryList();
        if (mode == "missing")
        {
            categories.RemoveAt(2);
        }
        if (mode == "duplicate")
        {
            categories.Add(categories[0]);
        }
        if (mode == "wrongMapping")
        {
            categories[0].CategoryName = "Unexpected category";
        }
        var response = new DataResponsive<List<Response.CategoryDto>>().returnData(
            mode == "empty" ? new() : categories, EResponseCode.SUCCESS);
        if (mode == "failed")
        {
            response = new DataResponsive<List<Response.CategoryDto>>().returnData(-7, "offline");
        }
        if (mode == "nullData")
        {
            response.Data = null!;
        }
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        show.Setup(x => x.GetCategoryListResult()).ReturnsAsync(mode == "nullResponse" ? null! : response);
        var controller = new CMS.Controllers.ShowController(show.Object, Mock.Of<IMediaClient>(), Mock.Of<ICategoryClient>());
        Assert.Equal(502, Assert.IsType<ObjectResult>(await controller.ShowCreate()).StatusCode);
        Assert.Equal(502, Assert.IsType<ObjectResult>(await controller.ShowManager()).StatusCode);
    }

    [Theory]
    [InlineData("officialUntouched")]
    [InlineData("legacyUntouched")]
    [InlineData("legacyOnlyUntouched")]
    [InlineData("absentFields")]
    [InlineData("nullStoredFields")]
    [InlineData("replace")]
    [InlineData("newLegacy")]
    [InlineData("clear")]
    [InlineData("readFailure")]
    [InlineData("nullDetail")]
    [InlineData("nullReadResponse")]
    [InlineData("nullCategories")]
    public async Task UpdatePreservesServerFieldsAndRequiresIntentForCategoryReplacement(string mode)
    {
        var storedIds = mode == "officialUntouched" ? new List<int> { 1, 2, 5 }
            : mode == "legacyOnlyUntouched" ? new List<int> { 7, 99 } : new List<int> { 1, 7, 8, 99 };
        var detail = new Response.ShowDto
        {
            ShowID = 9, Status = "READY", Director = mode == "nullStoredFields" ? null! : "Stored director",
            Performers = mode == "nullStoredFields" ? null! : "Stored performers",
            CategoryIdsJson = mode == "nullCategories" ? null! : storedIds,
            RolesJson = "[{\"title\":\"Stored\",\"extra\":1}]", CoreValuesJson = "{legacy",
            PosterUrl = ContentSecurityTests.Root + "Shows/S1/poster.jpg"
        };
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        var readback = new DataResponsive<Response.ShowGetDetail>().returnData(new() { ShowInfo = detail }, EResponseCode.SUCCESS);
        if (mode == "readFailure")
        {
            readback = new DataResponsive<Response.ShowGetDetail>().returnData(-7, "offline");
        }
        if (mode == "nullDetail")
        {
            readback.Data = null!;
        }
        show.Setup(x => x.GetDetailShowResult(It.Is<Request.ShowGetDetail>(r => r.ShowID == 9)))
            .ReturnsAsync(mode == "nullReadResponse" ? null! : readback);
        Request.ShowUpdate? sent = null;
        show.Setup(x => x.UpdateShow(It.IsAny<Request.ShowUpdate>())).Callback<Request.ShowUpdate>(r => sent = r)
            .ReturnsAsync(new DataResponsive().returnData(EResponseCode.SUCCESS));
        using var services = new ServiceCollection().AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ImageUrlOptions:ImageRootUrl"] = ContentSecurityTests.Root }).Build()).BuildServiceProvider();
        var http = new DefaultHttpContext
        {
            RequestServices = services,
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("UserData", JsonConvert.SerializeObject(new Users { UserID = 7, Username = "editor" }))
            }, "test"))
        };
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var controller = new CMS.Controllers.ShowController(show.Object, media.Object, Mock.Of<ICategoryClient>())
        {
            ControllerContext = new() { HttpContext = http }
        };
        var input = new SaveShowModel
        {
            ShowID = 9, ShowName = "Changed name", DetailsSubmitted = true, Producer = "New producer",
            CategoriesChanged = mode is "replace" or "newLegacy" or "clear",
            CategoryIdsJson = mode is "clear" or "legacyOnlyUntouched" ? new() : mode == "newLegacy" ? new() { 8 } : new() { 2, 6 },
            Director = mode == "absentFields" ? null : "Forged director", Performers = mode == "absentFields" ? null : "Forged performers",
            PosterUrl = ContentSecurityTests.Root + "Shows/S1/forged.jpg"
        };
        var result = Assert.IsType<JsonResult>(await controller.UpdateShow(input));
        var blocked = mode is "newLegacy" or "clear" or "readFailure" or "nullDetail" or "nullReadResponse" or "nullCategories";
        Assert.Equal(!blocked, (int)Newtonsoft.Json.Linq.JObject.FromObject(result.Value!)["ResponseCode"]! > 0);
        show.Verify(x => x.GetDetailShowResult(It.IsAny<Request.ShowGetDetail>()), Times.Once());
        show.Verify(x => x.UpdateShow(It.IsAny<Request.ShowUpdate>()), blocked ? Times.Never() : Times.Once());
        media.VerifyNoOtherCalls();
        if (!blocked)
        {
            Assert.NotNull(sent);
            Assert.Equal(detail.Director, sent.Director);
            Assert.Equal(detail.Performers, sent.Performers);
            Assert.Equal(mode == "replace" ? new[] { 2, 6 } : storedIds.ToArray(), sent.CategoryIdsJson);
            Assert.Equal(detail.RolesJson, sent.RolesJson);
            Assert.Equal(detail.CoreValuesJson, sent.CoreValuesJson);
            Assert.Equal(detail.PosterUrl, sent.PosterUrl);
            Assert.Null(sent.GalleryUrlsJson);
            Assert.Equal("Changed name", sent.ShowName);
            Assert.Equal("New producer", sent.Producer);
            Assert.Equal("READY", sent.Status);
        }
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(6, true)]
    [InlineData(7, false)]
    [InlineData(8, false)]
    [InlineData(99, false)]
    public async Task CreateAcceptsOfficialIdsWithoutDirectorOrPerformers(int categoryId, bool accepted)
    {
        Request.ShowInsert? sent = null;
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        show.Setup(x => x.InsertShow(It.IsAny<Request.ShowInsert>())).Callback<Request.ShowInsert>(r => sent = r)
            .ReturnsAsync(new DataResponsive<Response.ShowInsert>().returnData(EResponseCode.SUCCESS));
        using var services = new ServiceCollection().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build()).BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = services };
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        var controller = new CMS.Controllers.ShowController(show.Object, Mock.Of<IMediaClient>(MockBehavior.Strict), Mock.Of<ICategoryClient>())
        {
            ControllerContext = new() { HttpContext = http }
        };
        var result = Assert.IsType<JsonResult>(await controller.InsertShow(new()
        {
            ShowName = "New show", CategoriesChanged = false, CategoryIdsJson = new() { categoryId }
        }));
        Assert.Equal(accepted, (int)Newtonsoft.Json.Linq.JObject.FromObject(result.Value!)["ResponseCode"]! > 0);
        show.Verify(x => x.InsertShow(It.IsAny<Request.ShowInsert>()), accepted ? Times.Once() : Times.Never());
        if (accepted)
        {
            Assert.NotNull(sent);
            Assert.Null(sent.Director);
            Assert.Null(sent.Performers);
            Assert.Equal("DRAFT", sent.Status);
            Assert.Equal(new[] { categoryId }, sent.CategoryIdsJson);
        }
    }
}
