using Lib.Utils.InternalAuth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace APIs.Admin.Helpers;

public sealed class CmsActorAttribute : TypeFilterAttribute
{
    public CmsActorAttribute(string action) : base(typeof(CmsActorFilter))
    {
        Arguments = new object[] { action };
    }
}

public sealed class CmsActorFilter : IAuthorizationFilter
{
    public const string ItemKey = "CmsActorUsername";
    private readonly string action;
    private readonly IConfiguration configuration;

    public CmsActorFilter(string action, IConfiguration configuration)
    {
        this.action = action;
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
        var assertion = context.HttpContext.Request.Headers[CmsActorAssertion.HeaderName].ToString();
        if (!CmsActorAssertion.TryValidate(configuration["InternalApi:SiteServiceActorSigningKey"],
            assertion, action, DateTimeOffset.UtcNow, out var username))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        context.HttpContext.Items[ItemKey] = username;
    }

    public static string GetActor(HttpContext context)
    {
        return context.Items[ItemKey] as string ?? throw new InvalidOperationException("CMS actor was not authenticated.");
    }
}
