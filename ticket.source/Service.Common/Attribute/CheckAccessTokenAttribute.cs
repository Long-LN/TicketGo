using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Services.Common.IService;
using Services.Common.Service;

namespace Tranizi.BackendAPIs.Helper
{
    public class CheckAccessTokenFilter : IAsyncAuthorizationFilter
    {
        private readonly IAccessTokenService _accessTokenService;

        public CheckAccessTokenFilter(IAccessTokenService accessTokenService)
        {
            _accessTokenService = accessTokenService;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var userData = context.HttpContext.User.FindFirst("UserData")?.Value;
            if (string.IsNullOrEmpty(userData))
            {
                context.Result = new JsonResult(new DataResponsive
                {
                    ResponseCode = 401,
                    Description = "Unauthorized"
                })
                { StatusCode = StatusCodes.Status401Unauthorized };
                return;
            }
        }
    }

    public class CheckAccessTokenAttribute : TypeFilterAttribute
    {

        public CheckAccessTokenAttribute()
        : base(typeof(CheckAccessTokenFilter))
        {
        }
    }
}
