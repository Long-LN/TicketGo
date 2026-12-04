using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Model.Admin;
using Lib.Utils;
using Lib.Utils.InternalAuth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using MySQLHelpers;
using MySqlConnector;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace APIs.Admin.Helpers;

public sealed class LocalAdminAuthorizationFilter(IConfiguration configuration) : IAuthorizationFilter, IAsyncActionFilter, IOrderedFilter
{
    internal const string UserItem = "LocalAdminAuthenticatedUser";
    public int Order => int.MinValue;

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var request = context.HttpContext.Request;
        var key = configuration["Ticket:Local:AdminApiKey"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < 32 ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key),
                Encoding.UTF8.GetBytes(request.Headers[ApiKeyAuthorizationFilter.HeaderName].ToString())))
        {
            context.Result = new UnauthorizedResult();
            return;
        }
        var action = request.Method + ":" + request.PathBase + request.Path;
        if (!CmsActorAssertion.TryValidate(configuration["Ticket:Local:AdminActorSigningKey"],
            request.Headers[CmsActorAssertion.HeaderName].ToString(), action, DateTimeOffset.UtcNow,
            out var userId, out var username))
        {
            context.Result = new UnauthorizedResult();
            return;
        }
        try
        {
            var user = context.HttpContext.RequestServices.GetRequiredService<IUsersDAO>().SelectByUserID(userId);
            if (user.UserID != userId || !string.Equals(user.Username, username, StringComparison.Ordinal) || !user.Status || user.IsLock)
            {
                context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
                return;
            }
            // Only identity fields are copied; password data from the DAO never enters claims.
            var data = JsonSerializer.Serialize(new { user.UserID, user.Username });
            context.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, user.Username), new Claim("UserData", data)], "LocalCmsActor"));
            context.HttpContext.Items[UserItem] = user;
            context.HttpContext.Items[CmsActorFilter.ItemKey] = user.Username;
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            context.Result = new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
        }
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        MySqlConnection? bannerLock = null;
        try
        {
            if (context.ActionDescriptor is ControllerActionDescriptor action
                && action.ControllerName == "SystemManage"
                && action.ActionName is "InsertBanner" or "UpdateBanner" or "DeleteBanner" or "ToggleBannerStatus"
                    or "ToggleBannerCategoryStatus" or "DeleteBannerCategory" or "BatchSaveBanners")
            {
                try
                {
                    var helper = context.HttpContext.RequestServices.GetRequiredService<IMySQLHelperFactory>()
                        .GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
                    var settings = new MySqlConnectionStringBuilder(helper.cnnString) { Pooling = false };
                    // One session lock covers every local API writer for this schema, across processes.
                    // The unpooled connection closes in finally, including denied/failed/canceled actions.
                    bannerLock = new MySqlConnection(settings.ConnectionString);
                    await bannerLock.OpenAsync(context.HttpContext.RequestAborted);
                    await using var command = bannerLock.CreateCommand();
                    command.CommandText = "SELECT GET_LOCK(@name, 15);";
                    command.CommandTimeout = 20;
                    command.Parameters.AddWithValue("@name", "cms:banner:" + bannerLock.Database);
                    var acquired = await command.ExecuteScalarAsync(context.HttpContext.RequestAborted);
                    if (acquired == null || acquired == DBNull.Value || Convert.ToInt32(acquired) != 1)
                    {
                        context.Result = new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
                        return;
                    }
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                    context.Result = new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
                    return;
                }
            }
            AuthorizeAction(context);
            if (context.Result == null)
            {
                await next();
            }
        }
        finally
        {
            if (bannerLock != null)
            {
                await bannerLock.DisposeAsync();
            }
        }
    }

    private void AuthorizeAction(ActionExecutingContext context)
    {
        if (context.HttpContext.Items[UserItem] is not Users user || context.ActionDescriptor is not ControllerActionDescriptor action)
        {
            context.Result = new UnauthorizedResult();
            return;
        }
        var rules = LocalAdminPermission.Resolve(action.ControllerName, action.ActionName, context.ActionArguments.Values);
        if (rules.Length == 0)
        {
            context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
            return;
        }
        try
        {
            var roles = context.HttpContext.RequestServices.GetRequiredService<IUserRoleDAO>();
            var allowed = rules.Any(rule =>
            {
                var permission = roles.CheckPermission(user.UserID, rule.Function);
                return permission.IsGrant && permission.FunctionID > 0 && (rule.Operation switch
                {
                    "Read" => permission.IsRead,
                    "Insert" => permission.IsInsert,
                    "Update" => permission.IsUpdate,
                    "Delete" => permission.IsDelete,
                    _ => false
                });
            });
            if (allowed && action.ControllerName == "SystemManage" && action.ActionName == "BatchSaveBanners"
                && context.ModelState.IsValid
                && context.ActionArguments.Values.OfType<BannerBatchSave_RequestData>().SingleOrDefault() is { Banners: not null } batch)
            {
                var bannerDao = context.HttpContext.RequestServices.GetRequiredService<IBannerDAO>();
                var categories = bannerDao.GetBannerCategories(null, null, 1, 100);
                var category = categories.Categories.SingleOrDefault(item => item.CategoryCode == batch.CategoryCode);
                var stored = new List<BannerDto>();
                int total;
                var pageIndex = 1;
                do
                {
                    var page = bannerDao.GetBannerList(new GetBannerListRequest
                    {
                        CategoryCode = batch.CategoryCode,
                        PageIndex = pageIndex++,
                        PageSize = 100
                    });
                    if (page == null || page.Banners == null || page.TotalRecords < 0)
                    {
                        throw new InvalidOperationException("Local banner authorization snapshot is unavailable.");
                    }
                    total = page.TotalRecords;
                    stored.AddRange(page.Banners);
                    if (page.Banners.Count == 0)
                    {
                        break;
                    }
                } while (stored.Count < total && pageIndex <= 21);
                if (stored.Count != total || total > 2000)
                {
                    throw new InvalidOperationException("Local banner authorization snapshot is incomplete.");
                }
                allowed = LocalBannerBatchPermission.CanSave(batch, roles.CheckPermission(user.UserID, "BannerManage"),
                    category, stored, configuration["ImageUrlOptions:ImageRootUrl"]);
            }
            if (!allowed)
            {
                context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
                return;
            }
            foreach (var argument in context.ActionArguments.Values)
            {
                LocalAdminAudit.Apply(argument, user.Username);
            }
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            context.Result = new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
        }
    }
}
