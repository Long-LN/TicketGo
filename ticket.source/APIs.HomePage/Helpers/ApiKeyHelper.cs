using Lib.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;

namespace APIs.HomePage.Helpers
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
            var apiKeyConfigs = appSettings.GetSection("APIKeyPartner").Get<Dictionary<string, string>>();
            if (apiKeyConfigs == null)
            {
                NLogLogger.LogInfo("Chưa cấu hình key APIKeyPartner");
                context.Result = new ObjectResult(new { ResponseCode = -401, Description = "APIKey không hợp lệ", Extend = "Not Config" });
            }

            if (string.IsNullOrEmpty(apiKey) || !apiKeyConfigs.ContainsValue(apiKey))
            {
                context.Result = new ObjectResult(new { ResponseCode = -401, Description = "APIKey không hợp lệ" });
            }
        }
    }


}
