using System;
using System.Threading.Tasks;
using Lib.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace APIs.CDN.Helper
{
    public class ApiKeyAttribute : ServiceFilterAttribute
    {
        public ApiKeyAttribute()
            : base(typeof(ApiKeyAuthorizationFilter))
        {
        }
    }

    public class ApiKeyAuthorizationFilter : IAuthorizationFilter
    {
        private const string ApiKeyHeaderName = "X-API-KEY";

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            string apiKey = context.HttpContext.Request.Headers[ApiKeyHeaderName];
            var appSettings = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
            var apiKeyConfig = appSettings.GetValue<string>("APIKey");

            if (!Config.CheckAPIKey(apiKey, apiKeyConfig))
            {
                context.Result = new ObjectResult(new { ResponseCode = -401, Description = "APIKey không hợp lệ" });
            }
        }

    }


}
