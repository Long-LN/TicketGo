using CMS.Controllers.Common;
using CMS.Models;
using DataAccess.AdminAPI.DTO;
using Lib.Utils;
using Lib.Utils.Utility;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Net;
using System.Security.Claims;

namespace CMS.Helpers
{
    public static class AppContext
    {
        private static IHttpContextAccessor _httpContextAccessor;

        public static void Configure(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }
        public static HttpContext Current => _httpContextAccessor.HttpContext;

        public static string CurrentUserData
        {
            get
            {
                var isAuthen = Current.User.Identity.IsAuthenticated;
                return isAuthen ? Current.User.FindFirst("UserData").Value : string.Empty;
            }
        }

    }

    public static class UrlHelperExtensions
    {
        public static string Root(this IUrlHelper urlHelper)
        {
            var request = urlHelper.ActionContext.HttpContext.Request;
            return $"{request.Scheme}://{request.Host}{request.PathBase}/";
        }
    }

    public class IdentityHelper
    {
        public static Users CurrentAccount
        {
            get
            {
                var userData = AppContext.CurrentUserData;
                var user = !string.IsNullOrEmpty(userData) ? JsonConvert.DeserializeObject<Users>(userData) : new Users();
                return user;
            }
        }

        public static bool IsAuthenticated
        {
            get
            {
                return AppContext.Current.User.Identity.IsAuthenticated;
            }
        }

        public static int UserID
        {
            get
            {
                return CurrentAccount.UserID;
            }
        }
        public static string Username
        {
            get
            {
                return CurrentAccount.Username;
            }
        }

        public static bool IsAdministrator
        {
            get
            {
                return CurrentAccount.IsAdministrator;
            }
        }

        public static UserFunction Permission
        {
            get
            {
                var checkSession = AppContext.Current.Session.GetObject<UserFunction>(SessionsManager.SESSION_PERMISSION);
                if (checkSession != null)
                {
                    return checkSession;
                }
                else
                {
                    return new UserFunction();
                }
            }
        }

        public static string RootUrl
        {
            get
            {
                var request = AppContext.Current?.Request;
                return $"{request.Scheme}://{request.Host}{request.PathBase}/";
                //return $"{Config.Domain}";
            }
        }
        /// <summary>
        /// Lấy client ip
        /// </summary>
        /// <returns></returns>
        public static string ClientIP()
        {
            try
            {
                var clientIP = AppContext.Current.Request.Headers["X-Forwarded-For"].ToString();
                if (string.IsNullOrEmpty(clientIP)) clientIP = AppContext.Current.Connection.RemoteIpAddress.ToString();
                //X - Forwarded - For: client, proxy1, proxy2[2]
                //where the value is a comma + space separated list of IP addresses, the left-most being the original client, and each successive proxy that passed the request adding the IP address where it received the request from.In this example, the request passed through proxy1, proxy2, and then proxy3(not shown in the header).proxy3 appears as remote address of the request.
                if (!string.IsNullOrEmpty(clientIP) && clientIP.Split(',').Length > 1) clientIP = clientIP.Split(',')[0];
                return clientIP;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return AppContext.Current.Connection.RemoteIpAddress.ToString();
            }
        }

        public static string DeviceDetail()
        {
            AppContext.Current.Request.Cookies.TryGetValue("deviceDetail", out string deviceDetail);
            return WebUtility.UrlDecode(deviceDetail);
        }

        public static string CurrentUrl()
        {
            var request = AppContext.Current.Request;
            return $"{Config.GetPathBase()}{request.Path}{request.QueryString}";
        }
        public static async Task SetAuthen(Users user)
        {

            try
            {
                List<Claim> claims = new List<Claim>
                {
                    new Claim("UserData",JsonConvert.SerializeObject(user))
                };
                ClaimsIdentity identity = new ClaimsIdentity(claims, "cookie1400_CMS");
                ClaimsPrincipal principal = new ClaimsPrincipal(identity);
                await Helpers.AppContext.Current.SignInAsync(
                         scheme: "LoginAuthen",
                         principal: principal,
                         properties: new AuthenticationProperties
                         {
                             IsPersistent = true,
                             ExpiresUtc = DateTime.UtcNow.AddHours(6)
                         });
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }

            await Task.CompletedTask; // Bắt buộc để phương thức async Task hợp lệ
        }

        public static async Task RemoveAuthen()
        {
            await AppContext.Current.SignOutAsync(
                    scheme: "LoginAuthen");
        }
    }
}
