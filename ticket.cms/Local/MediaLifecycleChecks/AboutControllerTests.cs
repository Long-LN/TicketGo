using System.Security.Claims;
using APIClient.Ticket.Admin.IAPIClient;
using CMS.Controllers;
using CMS.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using Moq;
using Xunit;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace MediaLifecycleChecks;

public sealed class AboutControllerTests
{
    [Fact]
    public async Task RealFormBindingPreservesExplicitEmptyForClear()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddControllersWithViews();
        using var provider = services.BuildServiceProvider();
        var metadata = provider.GetRequiredService<IModelMetadataProvider>().GetMetadataForProperty(typeof(AboutEditModel), nameof(AboutEditModel.ContentHTML));
        var http = new DefaultHttpContext();
        var action = new ActionContext { HttpContext = http };
        var values = new FormValueProvider(BindingSource.Form, new FormCollection(new Dictionary<string, StringValues> { ["ContentHTML"] = "" }), System.Globalization.CultureInfo.InvariantCulture);
        var binding = DefaultModelBindingContext.CreateBindingContext(action, values, metadata, null, "ContentHTML");
        await new SimpleTypeModelBinder(typeof(string), NullLoggerFactory.Instance).BindModelAsync(binding);
        Assert.True(binding.Result.IsModelSet);
        Assert.Equal("", binding.Result.Model);
        // Binding precedes MVC validation, so entries are still Unvalidated here.
        Assert.Equal(0, binding.ModelState.ErrorCount);
    }

    [Fact]
    public async Task ReadReturnsCurrentAboutWithoutWriting()
    {
        var info = new Response.AboutInfo { ContentID = 1, ContentHTML = "<p>fixture</p>" };
        var client = new Mock<IAboutClient>(MockBehavior.Strict);
        client.Setup(value => value.GetAbout()).ReturnsAsync(new Response.AboutGet { AboutInfo = info });
        var result = Assert.IsType<ViewResult>(await new AboutController(client.Object).AboutManage());
        Assert.Same(info, result.Model);
        client.Verify(value => value.GetAbout(), Times.Once);
        client.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task FailedReadDoesNotOpenAnEmptyWritableForm()
    {
        var client = new Mock<IAboutClient>();
        client.Setup(value => value.GetAbout()).ReturnsAsync((Response.AboutGet?)null);
        var controller = new AboutController(client.Object);
        await controller.AboutManage();
        Assert.Equal(true, controller.ViewData["ReadFailed"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<p>Giới thiệu fixture</p>")]
    public async Task SaveUsesAuthenticatedActorAndPreservesExplicitEmpty(string html)
    {
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        accessor.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("UserData", "{\"UserID\":777,\"Username\":\"about.fixture\"}")
        }, "fixture"));
        CMS.Helpers.AppContext.Configure(accessor);
        var response = new DataResponsive().returnData(EResponseCode.SUCCESS);
        var client = new Mock<IAboutClient>(MockBehavior.Strict);
        client.Setup(value => value.UpdateAbout(It.Is<Request.AboutUpdate>(request => request.ContentHTML == html && request.UpdatedBy == "about.fixture"))).ReturnsAsync(response);
        var controller = new AboutController(client.Object);
        var result = Assert.IsType<JsonResult>(await controller.Update(new AboutEditModel { ContentHTML = html }));
        Assert.Same(response, result.Value);
        client.VerifyAll();
    }

    [Fact]
    public async Task MissingContentNeverCallsClient()
    {
        var client = new Mock<IAboutClient>(MockBehavior.Strict);
        var result = Assert.IsType<JsonResult>(await new AboutController(client.Object).Update(new AboutEditModel()));
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, Assert.IsType<DataResponsive>(result.Value).ResponseCode);
        client.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task InvalidBindingNeverCallsClient()
    {
        var client = new Mock<IAboutClient>(MockBehavior.Strict);
        var controller = new AboutController(client.Object);
        controller.ModelState.AddModelError("ContentHTML", "fixture binding error");
        var result = Assert.IsType<JsonResult>(await controller.Update(new AboutEditModel { ContentHTML = "" }));
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, Assert.IsType<DataResponsive>(result.Value).ResponseCode);
        client.VerifyNoOtherCalls();
    }
}
