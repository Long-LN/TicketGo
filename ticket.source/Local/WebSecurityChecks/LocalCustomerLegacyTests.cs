using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using WEB.Ticket.Helpers;
using Xunit;

namespace WebSecurityChecks;

public class LocalCustomerLegacyTests
{
    [Theory]
    [InlineData("Home", "Register", true)]
    [InlineData("Home", "ForgotPassword", true)]
    [InlineData("Home", "ResetPassword", true)]
    [InlineData("Home", "VerifyOTP", true)]
    [InlineData("Home", "Login", false)]
    [InlineData("Home", "Logout", false)]
    [InlineData("Other", "Register", false)]
    public void Local_filter_blocks_only_the_unopened_home_account_flows(string controller, string action, bool blocked)
    {
        var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ControllerActionDescriptor { ControllerName = controller, ActionName = action });
        var context = new ActionExecutingContext(actionContext, new List<IFilterMetadata>(), new Dictionary<string, object?>(), new object());

        new LocalCustomerLegacyActionsFilter().OnActionExecuting(context);

        if (blocked)
        {
            Assert.Equal(503, Assert.IsType<ObjectResult>(context.Result).StatusCode);
            Assert.Equal("no-store", context.HttpContext.Response.Headers.CacheControl);
        }
        else
        {
            Assert.Null(context.Result);
        }
    }
}
