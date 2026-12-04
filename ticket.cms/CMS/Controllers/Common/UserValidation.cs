using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;

using Lib.Utils;
using Lib.Utils.Utility;

namespace CMS.Controllers.Common
{
    public class UserValidation
    {
        public bool CheckPermissionUser(HttpContext httpContext, string Action, int UserId, bool IsAdmin = false)
        {
            try
            {
                if (string.IsNullOrEmpty(Action))
                {
                    return false;
                }
                var m_function = httpContext.RequestServices.GetRequiredService<IFunctionsDAO>().GetFunctionByActionName(Action);
                if (m_function == null || m_function.FunctionID <= 0)
                    return false;

                var permission = new UserFunction();
                //Nếu user là admin -> full quyền
                if (IsAdmin)
                {
                    permission.FunctionID = m_function.FunctionID;
                    permission.FunctionName = m_function.FunctionName;
                    permission.ActionName = Action;
                    permission.UserID = UserId;
                    permission.IsGrant = true;
                    permission.IsInsert = true;
                    permission.IsUpdate = true;
                    permission.IsDelete = true;
                }
                else //Lấy quyền của user khi truy cập chức năng
                {
                    permission = httpContext.RequestServices.GetRequiredService<IUserRoleDAO>().CheckPermission(UserId, Action);
                }

                if (permission == null || permission.FunctionID == 0)
                {
                    //HttpContext.Current.Session.Abandon();
                    return false;
                }
                httpContext.Session.SetObject(SessionsManager.SESSION_PERMISSION, permission);
                return true;
            }
            catch (Exception ex)
            {
                NLogLogger.LogInfo(ex.ToString());
                return false;
            }
        }
    }
}
