using CMS.Models;
using DataAccess.AdminAPI.DAO;
using Lib.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CMS.Helpers;

// Resolve the permission from a server-owned folder map, never a client-supplied action name.
public sealed class MediaPermissionAttribute(string operation) : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!IdentityHelper.IsAuthenticated) { context.Result = new UnauthorizedResult(); return; }
        var services = context.HttpContext.RequestServices;
        var user = services.GetRequiredService<IUsersDAO>().SelectByUserID(IdentityHelper.UserID);
        if (user == null || !user.Status ||
            (services.GetRequiredService<IConfiguration>().GetValue<bool>("Ticket:Local:Enabled") && user.IsLock))
        {
            context.Result = new ForbidResult();
            return;
        }
        string folder = "CMS-Editor";
        if (operation != "modal")
        {
            var args = context.ActionArguments;
            args.TryGetValue("requestData", out var data);
            if (operation == "delete")
            {
                var url = args.TryGetValue("fullPath", out var fullPath) ? fullPath as string
                    : data?.GetType().GetProperty("FullPath")?.GetValue(data) as string;
                var root = services.GetRequiredService<IConfiguration>()["ImageUrlOptions:ImageRootUrl"];
                if (!ContentSecurity.TryGetMediaPath(url, root, out var path)) { context.Result = new BadRequestResult(); return; }
                folder = path.Contains('/') ? path[..path.LastIndexOf('/')] : "";
            }
            else if (operation == "read")
            {
                var prefix = data?.GetType().GetProperty("Prefix")?.GetValue(data) as string;
                if (prefix != "Ticket/CMS-Editor/") { context.Result = new BadRequestResult(); return; }
            }
            else folder = data?.GetType().GetProperty("FilePath")?.GetValue(data) as string ?? "";
        }
        if (!ContentSecurity.IsAllowedFolder(folder)) { context.Result = new BadRequestResult(); return; }
        var actions = folder switch
        {
            "Banner" => new[] { "BannerManage" },
            "NewsArticle" => new[] { "NewsManage" },
            "Staff" or "Sponsor" or "SitePartner" => new[] { "StaffSponsorManage" },
            "SiteService" => new[] { "SiteServiceManage" },
            "BusinessSector" => new[] { "BusinessSectorManage" },
            "Capability" => new[] { "CapabilityManage" },
            "CMS-Editor" when services.GetRequiredService<IConfiguration>().GetValue<bool>("Ticket:Local:Enabled")
                => new[] { "ShowManager", "NewsManage", "StaffSponsorManage", "AboutManage" },
            "CMS-Editor" => new[] { "ShowManager", "NewsManage", "StaffSponsorManage" },
            _ => new[] { "ShowManager" }
        };
        var roles = services.GetRequiredService<IUserRoleDAO>();
        var allowed = user.IsAdministrator || actions.Any(action =>
        {
            var permission = roles.CheckPermission(IdentityHelper.UserID, action);
            return permission != null && permission.FunctionID > 0 && (operation switch
            {
                "delete" => permission.IsDelete,
                "read" or "modal" => permission.IsRead,
                _ => permission.IsInsert || permission.IsUpdate
            });
        });
        if (!allowed) context.Result = new ForbidResult();
    }
}
