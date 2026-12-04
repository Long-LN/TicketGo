using System.Globalization;
using APIClient.Ticket.Admin.IAPIClient;
using CMS.Helpers;
using Lib.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Moq;
using Xunit;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace Security.Tests;

public class HallDateBindingTests
{
    [Theory]
    [InlineData("", "", true)]
    [InlineData("06/10/2026", "06/10/2026", true)]
    [InlineData("05/10/2026", "06/10/2026", true)]
    [InlineData("06/10/2026", "05/10/2026", false)]
    [InlineData("06/10/2026", "", true)]
    [InlineData("", "06/10/2026", true)]
    [InlineData("2026-10-06", "2026-10-06", false)]
    public async Task RegisteredMvcBinderAndHallActionPreserveDateFilterSemantics(string from, string to, bool allowed)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddControllersWithViews(options => options.ModelBinderProviders.Insert(0, new DateTimeBinderProvider()));
        using var provider = services.BuildServiceProvider();
        Assert.IsType<DateTimeBinderProvider>(provider.GetRequiredService<IOptions<MvcOptions>>().Value.ModelBinderProviders[0]);
        var context = new DefaultHttpContext { RequestServices = provider };
        var action = new ActionContext(context, new RouteData(), new ControllerActionDescriptor(), new ModelStateDictionary());
        var values = new QueryStringValueProvider(BindingSource.Query, new QueryCollection(new Dictionary<string, StringValues>
        {
            ["fromDate"] = from, ["toDate"] = to
        }), CultureInfo.InvariantCulture);
        var metadata = provider.GetRequiredService<IModelMetadataProvider>().GetMetadataForType(typeof(DateTime?));
        var factory = provider.GetRequiredService<IModelBinderFactory>();
        var binder = factory.CreateBinder(new ModelBinderFactoryContext { Metadata = metadata, BindingInfo = new BindingInfo(), CacheToken = metadata });
        var bound = new Dictionary<string, DateTime?>();
        foreach (var name in new[] { "fromDate", "toDate" })
        {
            var binding = DefaultModelBindingContext.CreateBindingContext(action, values, metadata, null, name);
            await binder.BindModelAsync(binding);
            bound[name] = binding.Result.IsModelSet ? (DateTime?)binding.Result.Model : null;
        }
        var client = new Mock<ISystemManageClient>(MockBehavior.Strict);
        if (allowed)
        {
            client.Setup(x => x.HallManage_GetListResponse(It.IsAny<Request.HallManageGetList>()))
                .ReturnsAsync((Request.HallManageGetList request) =>
                {
                    Assert.Equal(string.IsNullOrEmpty(from) ? null : DateTime.ParseExact(from, "dd/MM/yyyy", CultureInfo.InvariantCulture), request.FromDate);
                    Assert.Equal(string.IsNullOrEmpty(to) ? null : DateTime.ParseExact(to, "dd/MM/yyyy", CultureInfo.InvariantCulture), request.ToDate);
                    Assert.Equal(1, request.PageIndex);
                    Assert.Equal(20, request.PageSize);
                    return new DataResponsive<Response.HallManageGetList> { ResponseCode = 1, Data = new Response.HallManageGetList() };
                });
        }
        var controller = new CMS.Controllers.SystemManageController(null!, client.Object, null!, null!)
        {
            ControllerContext = new ControllerContext(action)
        };
        Assert.IsType<PartialViewResult>(await controller.HallManage_Partial("", "", 1, 20, 0, bound["fromDate"], bound["toDate"]));
        client.Verify(x => x.HallManage_GetListResponse(It.IsAny<Request.HallManageGetList>()), allowed ? Times.Once() : Times.Never());
        if (!allowed)
        {
            Assert.NotNull(controller.ViewBag.ErrorMessage);
        }
        client.VerifyNoOtherCalls();
    }
}
