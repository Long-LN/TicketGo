using Lib.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace APIs.Admin.Helpers;

// Internal CMS calls fail closed until both services receive the shared key.
public sealed class ApiKeyAttribute : TypeFilterAttribute
{
    public ApiKeyAttribute() : base(typeof(ApiKeyAuthorizationFilter)) { }
}

public sealed class CmsInternalApiKeyAttribute : TypeFilterAttribute
{
    public CmsInternalApiKeyAttribute() : base(typeof(ApiKeyAuthorizationFilter)) { }
}

public sealed class ApiKeyAuthorizationFilter : IAuthorizationFilter
{
    public const string HeaderName = "X-API-KEY";
    private readonly IConfiguration configuration;

    public ApiKeyAuthorizationFilter(IConfiguration configuration)
    {
        this.configuration = configuration;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (configuration.GetValue<bool>("Ticket:Local:Enabled"))
        {
            if (!context.HttpContext.Items.ContainsKey(LocalAdminAuthorizationFilter.UserItem))
            {
                context.Result = new UnauthorizedResult();
            }
            return;
        }
        var configuredKey = configuration["APIKey"];
        var suppliedKey = context.HttpContext.Request.Headers[HeaderName].ToString();
        if (!Config.CheckAPIKey(suppliedKey, configuredKey))
        {
            context.Result = new UnauthorizedResult();
        }
    }
}
