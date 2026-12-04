using System.Security.Claims; // Giữ lại using này
using System.Web; // Giữ lại using này
using CMS.Controllers.Common;
using CMS.Helpers;
using CMS.Models;
using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;
using Lib.Utils;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Lib.Utils.Utility;
using Microsoft.AspNetCore.Authentication; // Giữ lại using này
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json; // Giữ lại using này

namespace CMS.Controllers
{
    public class AccountController : Controller
    {

        private readonly IUsersDAO usersDAO;
        private readonly IFunctionsDAO functionsDAO;
        private readonly IUsersLogDAO usersLogDAO;
        private readonly IErrorLogDAO errorLogDAO;
        private readonly IUserRoleDAO userRoleDAO;
        private static int UserID = 0;
        public static bool IsAdministrator = false;

        public AccountController(IUsersDAO usersDAO, IFunctionsDAO functionsDAO, IUsersLogDAO usersLogDAO, IErrorLogDAO errorLogDAO, IUserRoleDAO userRoleDAO)
        {
            this.usersDAO = usersDAO;
            this.functionsDAO = functionsDAO;
            this.usersLogDAO = usersLogDAO;
            this.errorLogDAO = errorLogDAO;
            this.userRoleDAO = userRoleDAO;
        }

        public IActionResult Index()
        {
            return View();
        }

        #region Đăng nhập
        public IActionResult FormLogin(string returnUrl = "/")
        {

            _ = IdentityHelper.RemoveAuthen();
            foreach (string cookie in Helpers.AppContext.Current.Request.Cookies.Keys)
            {
                Helpers.AppContext.Current.Response.Cookies.Delete(cookie);
            }

            Helpers.AppContext.Current.Session.Clear();
            if (!Url.IsLocalUrl(returnUrl))
            {
                returnUrl = "/";
            }
            Helpers.AppContext.Current.Session.SetString("returnUrl", returnUrl);
            ViewBag.returnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("login")]
        public IActionResult Login(string username, string password)
        {
            var responseData = new ResponseData();
            try
            {
                if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                    return Ok(new ResponseData { ResponseCode = -1, Description = "Thông tin tài khoản hoặc mật khẩu không chính xác" });
                var Password = Encrypt.MD5(password.Trim());
                int checkLogin = usersDAO.Authentication(username.Trim(), Password);
                if (checkLogin > 0)
                {
                    var m_Users = new Users();
                    m_Users = usersDAO.GetByUsername(username.Trim());

                    if (m_Users != null && m_Users.UserID > 0)
                    {
                        var Log = new UsersLog();
                        Log.ClientIP = IdentityHelper.ClientIP();
                        Log.FunctionID = 9999;
                        Log.UserID = m_Users.UserID;
                        Log.LogType = 1;
                        Log.FunctionName = "Đăng Nhập Hệ Thống";
                        Log.Description = "Tài khoản " + m_Users.Username + " Đăng nhập hệ thống";
                        var insertLog = usersLogDAO.InsertUsersLog(Log);

                        if (m_Users.Status)
                        {
                            Helpers.AppContext.Current.Session.SetInt32("LoginType", 1);
                            string SessionID = Helpers.AppContext.Current.Session.Id;
                            // lưu thông tinn user 
                            SetSessionValue(m_Users);
                            IdentityHelper.SetAuthen(m_Users).Wait();


                            var UrlRedirect = Helpers.AppContext.Current.Session.GetString("returnUrl") == null ? IdentityHelper.RootUrl : HttpUtility.UrlDecode(Helpers.AppContext.Current.Session.GetString("returnUrl"));
                            if (!Url.IsLocalUrl(UrlRedirect)) UrlRedirect = IdentityHelper.RootUrl;

                            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled")
                                && (UrlRedirect.StartsWith("/Dashboard", StringComparison.OrdinalIgnoreCase)
                                    || UrlRedirect.StartsWith("/forbidden", StringComparison.OrdinalIgnoreCase)))
                            {
                                UrlRedirect = Url.Action("Index", "Home");
                            }

                            responseData.ResponseCode = 1;
                            responseData.Description = "Đăng nhập thành công";
                            responseData.Extend = UrlRedirect;
                            return Ok(responseData);
                        }

                        responseData.ResponseCode = -1;
                        responseData.Description = "Thông tin tài khoản hoặc mật khẩu không chính xác";
                        return Ok(responseData);
                    }
                }

                responseData.ResponseCode = -1;
                responseData.Description = "Thông tin tài khoản hoặc mật khẩu không chính xác";
                return Ok(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);

                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống bận vui lòng quay lại sau!";
                return Ok(responseData);
            }
        }

        public IActionResult LogOutTask()
        {
            var path = Helpers.AppContext.Current.Request.Path;
            IdentityHelper.RemoveAuthen().Wait();
            var cookieOptions = new CookieOptions
            {
                Expires = DateTime.Now.AddDays(-1),
                Secure = true,
                HttpOnly = true,
                Path = "/"
            };
            foreach (string cookie in Request.Cookies.Keys)
            {
                Helpers.AppContext.Current.Response.Cookies.Delete(cookie, cookieOptions);
            }
            Helpers.AppContext.Current.Session.Clear();



            return Redirect($"{IdentityHelper.RootUrl}Account/FormLogin");
        }

        private void SetSessionValue(Users info)
        {
            NLogLogger.LogInfo("Set Session Info");
            Helpers.AppContext.Current.Session.SetBoolean(SessionsManager.SESSION_ISADMIN, info.IsAdministrator);
            Helpers.AppContext.Current.Session.SetObject(SessionsManager.SESSION_USER, info);
            Helpers.AppContext.Current.Session.SetString(SessionsManager.SESSION_USERNAME, info.Username);
            Helpers.AppContext.Current.Session.SetInt32(SessionsManager.SESSION_USERID, info.UserID);
            Helpers.AppContext.Current.Session.SetBoolean(SessionsManager.SESSION_STATUS, info.Status);
        }
        #endregion
    }
}
