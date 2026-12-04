using Lib.Utils;
using Lib.Utils.Utility;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Model.HomePage;
using Newtonsoft.Json;
using System.Net;
using System.Security.Claims;

namespace Identity.WebTicket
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
            var scheme = request.Headers["X-Forwarded-Proto"].FirstOrDefault() ?? request.Scheme;
            return $"{scheme}://{request.Host}{request.PathBase}/";
            //return $"{Config.Domain}";
        }
    }

    public class IdentityHelper
    {
        public static UserAuthenticateInfo CurrentAccount
        {
            get
            {
                var userData = AppContext.CurrentUserData;
                var user = !string.IsNullOrEmpty(userData) ? JsonConvert.DeserializeObject<UserAuthenticateInfo>(userData) : new UserAuthenticateInfo();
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
                return CurrentAccount.UserId;
            }
        }

        public static string RootUrl
        {
            get
            {
                var request = AppContext.Current?.Request;
                var scheme = request.Headers["X-Forwarded-Proto"].FirstOrDefault() ?? request.Scheme;
                return $"{scheme}://{request.Host}{request.PathBase}/";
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
        public static async Task SetAuthen(UserAuthenticateInfo user)
        {

            try
            {
                List<Claim> claims = new List<Claim>
                {
                    new Claim("UserData",JsonConvert.SerializeObject(user))
                };
                ClaimsIdentity identity = new ClaimsIdentity(claims, "cookieLogin");
                ClaimsPrincipal principal = new ClaimsPrincipal(identity);
                await AppContext.Current.SignInAsync(
                         scheme: "LoginAuthen",
                         principal: principal,
                         properties: new AuthenticationProperties
                         {
                             IsPersistent = true,
                             ExpiresUtc = DateTime.UtcNow.AddHours(6)
                         });
                
                AppContext.Current.User = principal;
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

        public static void SetSessionValue(UserAuthenticateInfo info)
        {
            NLogLogger.LogInfo("Set Session Info");
            AppContext.Current.Session.SetObject(SessionsManager.SESSION_USER, info);
            AppContext.Current.Session.SetInt32(SessionsManager.SESSION_USERID, info.UserId);
        }
    }

    public static class SessionExtensions
    {
        public static void SetObject(this ISession session, string key, object value)
        {
            session.SetString(key, JsonConvert.SerializeObject(value));
        }

        public static T GetObject<T>(this ISession session, string key)
        {
            var value = session.GetString(key);
            return value == null ? default : JsonConvert.DeserializeObject<T>(value);
        }

        public static void SetBoolean(this ISession session, string key, bool value)
        {
            session.Set(key, BitConverter.GetBytes(value));
        }

        public static bool? GetBoolean(this ISession session, string key)
        {
            var data = session.Get(key);
            if (data == null)
            {
                return null;
            }
            return BitConverter.ToBoolean(data, 0);
        }

        public static void SetDouble(this ISession session, string key, double value)
        {
            session.Set(key, BitConverter.GetBytes(value));
        }

        public static double? GetDouble(this ISession session, string key)
        {
            var data = session.Get(key);
            if (data == null)
            {
                return null;
            }
            return BitConverter.ToDouble(data, 0);
        }

    }
}
