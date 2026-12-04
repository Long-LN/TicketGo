using CMS.Controllers;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Security.Tests;

public class HallShowAntiforgeryTests
{
    public static IEnumerable<object[]> Receivers()
    {
        foreach (var action in new[] { "HallManage_Insert", "HallManage_Update", "HallManage_Delete", "HallManage_ChangeStatus", "HallManage_UpdateSeatCoordinates" })
        {
            yield return new object[] { typeof(SystemManageController), action };
        }
        foreach (var action in new[] { "InsertShow", "UpdateShow", "DeleteShow", "ChangeStatus" })
        {
            yield return new object[] { typeof(ShowController), action };
        }

    }

    [Theory]
    [MemberData(nameof(Receivers))]
    public async Task ReceivingFilterRejectsMissingAndInvalidTokensAndAcceptsMatchingToken(Type controller, string action)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddControllersWithViews();
        services.AddAntiforgery(options => { options.HeaderName = "X-CSRF-TOKEN"; });
        using var provider = services.BuildServiceProvider();
        var factory = controller.GetMethod(action)!.GetCustomAttributes(true)
            .Concat(controller.GetCustomAttributes(true))
            .OfType<IFilterFactory>().Single(attribute => attribute is ValidateAntiForgeryTokenAttribute or AutoValidateAntiforgeryTokenAttribute);
        var issuing = new DefaultHttpContext { RequestServices = provider };
        var tokens = provider.GetRequiredService<IAntiforgery>().GetAndStoreTokens(issuing);
        var cookieName = provider.GetRequiredService<IOptions<AntiforgeryOptions>>().Value.Cookie.Name;
        foreach (var value in new[] { null, "invalid-token", tokens.RequestToken })
        {
            var http = new DefaultHttpContext { RequestServices = provider };
            http.Request.Method = "POST";
            http.Request.Headers.Cookie = cookieName + "=" + tokens.CookieToken;
            if (value != null)
            {
                http.Request.Headers["X-CSRF-TOKEN"] = value;
            }
            var filter = factory.CreateInstance(provider);
            var context = new AuthorizationFilterContext(new ActionContext(http, new RouteData(), new ActionDescriptor()), new List<IFilterMetadata> { filter });
            await Assert.IsAssignableFrom<IAsyncAuthorizationFilter>(filter).OnAuthorizationAsync(context);
            if (value == tokens.RequestToken)
            {
                Assert.Null(context.Result);
            }
            else
            {
                Assert.IsAssignableFrom<BadRequestResult>(context.Result);
            }
        }
    }
}
