using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CMS.Helpers;

public sealed class LocalVoucherWriteAttribute : TypeFilterAttribute
{
    public LocalVoucherWriteAttribute(string operation) : base(typeof(LocalVoucherWriteFilter))
    {
        Arguments = [operation];
    }
}

public sealed class LocalVoucherWriteFilter(string operation, IConfiguration configuration, IAntiforgery antiforgery) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var local = configuration.GetValue<bool>("Ticket:Local:Enabled");
        var permission = operation;
        if (operation == "Save")
        {
            permission = "IsInsert";
            if (local)
            {
                if (!context.HttpContext.Request.HasFormContentType) { context.Result = new BadRequestResult(); return; }
                var form = await context.HttpContext.Request.ReadFormAsync(context.HttpContext.RequestAborted);
                if (!form.TryGetValue("VoucherID", out var ids) || ids.Count != 1 || !long.TryParse(ids[0], out var identifier) || identifier < 0) { context.Result = new BadRequestResult(); return; }
                permission = identifier > 0 ? "IsUpdate" : "IsInsert";
            }
        }
        new AllowPermissionFilter("VoucherManagement", [permission]).OnAuthorization(context);
        if (context.Result != null || !local) return;
        try { await antiforgery.ValidateRequestAsync(context.HttpContext); }
        catch (AntiforgeryValidationException) { context.Result = new BadRequestResult(); }
    }
}
