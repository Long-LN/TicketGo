using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WEB.Ticket.Helpers;

// Registered only for local: reject unopened legacy credential flows before client/logging calls.
public sealed class LocalCustomerLegacyActionsFilter : ActionFilterAttribute
{
    private static readonly HashSet<string> Blocked = new(StringComparer.OrdinalIgnoreCase)
    {
        "Register", "ForgotPassword", "VerifyOTP", "ResetPassword", "ResetPasswordSuccess",
        "VerifyEmail", "ResendVerifyEmail", "ResendOTP"
    };

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.ActionDescriptor is ControllerActionDescriptor action &&
            ((action.ControllerName == "Home" && Blocked.Contains(action.ActionName)) ||
             (action.ControllerName == "BookTicket" && action.ActionName is "ProcessCheckout" or "CalculateVoucher" or "GetStep")))
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            context.Result = new ObjectResult(new DataResponsive().returnData(EResponseCode.FAIL, "Chức năng tài khoản này chưa mở trên website local."))
            {
                StatusCode = 503
            };
        }
    }
}
