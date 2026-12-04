using CMS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CMS.Helpers;

public sealed class ScheduleWritePermissionFilter : IAsyncAuthorizationFilter
{
    private readonly IConfiguration configuration;
    private readonly bool isPriceStep;

    public ScheduleWritePermissionFilter(IConfiguration configuration, bool isPriceStep)
    {
        this.configuration = configuration;
        this.isPriceStep = isPriceStep;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var allowed = new[] { UserPermission.IsInsert.ToString(), UserPermission.IsUpdate.ToString() };
        if (configuration.GetValue<bool>("Ticket:Local:Enabled"))
        {
            if (!context.HttpContext.Request.HasFormContentType)
            {
                context.Result = new BadRequestResult();
                return;
            }
            var form = await context.HttpContext.Request.ReadFormAsync(context.HttpContext.RequestAborted);
            var isUpdate = isPriceStep || (int.TryParse(form["ScheduleId"], out var scheduleId) && scheduleId > 0);
            allowed = new[] { (isUpdate ? UserPermission.IsUpdate : UserPermission.IsInsert).ToString() };
        }
        new AllowPermissionFilter("ScheduleManager", allowed).OnAuthorization(context);
    }
}
