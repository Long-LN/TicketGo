using System;
using CMS.Controllers.Common;
using CMS.Models;
using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;
using Lib.Utils;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Lib.Utils.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CMS.Helpers
{
    public class AllowPermissionAttribute : TypeFilterAttribute
    {

        public AllowPermissionAttribute(string action, params UserPermission[] allowed)
        : base(typeof(AllowPermissionFilter))
        {
            var allowedString = allowed.Select(r => r.ToString()).ToArray();
            Arguments = new object[] { action, allowedString };
        }
    }

    public class AllowPermissionFilter : IAuthorizationFilter
    {
        private readonly string action;
        private readonly string[] allowed;

        public AllowPermissionFilter(string action, string[] allowed)
        {
            this.action = action;
            this.allowed = allowed;
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            if (!IdentityHelper.IsAuthenticated)
            {
                context.Result = new ForbidResult();
                return;
            }
            var UserId = IdentityHelper.UserID;
            var user = context.HttpContext.RequestServices.GetRequiredService<IUsersDAO>().SelectByUserID(UserId);
            if (user == null || !user.Status ||
                (context.HttpContext.RequestServices.GetRequiredService<IConfiguration>().GetValue<bool>("Ticket:Local:Enabled") && user.IsLock))
            {
                context.Result = new ForbidResult();
                IdentityHelper.RemoveAuthen().Wait();
                return;
            }
            try
            {
                if (string.IsNullOrEmpty(action))
                {
                    context.Result = new ForbidResult();
                    return;
                }
                var m_function = context.HttpContext.RequestServices.GetRequiredService<IFunctionsDAO>().GetFunctionByActionName(action);
                if (m_function == null || m_function.FunctionID <= 0)
                {
                    context.Result = new ForbidResult();
                    return;
                }

                var permission = new UserFunction();
                //Nếu user là admin -> full quyền
                if (user.IsAdministrator)
                {
                    permission.FunctionID = m_function.FunctionID;
                    permission.FunctionName = m_function.FunctionName;
                    permission.ActionName = action;
                    permission.UserID = UserId;
                    permission.IsGrant = true;
                    permission.IsInsert = true;
                    permission.IsUpdate = true;
                    permission.IsDelete = true;
                    permission.IsRead = true;
                }
                else //Lấy quyền của user khi truy cập chức năng
                {
                    permission = context.HttpContext.RequestServices.GetRequiredService<IUserRoleDAO>().CheckPermission(UserId, action);
                }

                if (permission == null || permission.FunctionID == 0)
                {
                    context.Result = new ForbidResult();
                    return;
                }
                if (!HasPermissionAllowed(permission, allowed))
                {
                    context.Result = new ForbidResult();
                    return;
                }
                context.HttpContext.Session.SetObject(SessionsManager.SESSION_PERMISSION, permission);
                return;
            }
            catch (Exception ex)
            {
                NLogLogger.LogInfo(ex.ToString());
                context.Result = new ForbidResult();
                return;
            }
        }

        public static bool HasPermissionAllowed(UserFunction userFunc, string[] allowed)
        {
            if (!userFunc.IsGrant)
            {
                return false;
            }
            foreach (var perm in allowed)
            {
                var prop = typeof(UserFunction).GetProperty(perm);
                if (prop == null || !(prop.GetValue(userFunc) is bool b) || !b)
                {
                    return false;
                }
            }
            return true;
        }
    }

}
