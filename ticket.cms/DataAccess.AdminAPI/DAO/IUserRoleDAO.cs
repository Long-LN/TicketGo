using DataAccess.AdminAPI.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccess.AdminAPI.DAO
{
    public interface IUserRoleDAO
    {
        #region Quyền truy cập chức năng
        UserFunction CheckPermission(int userID, string actionName);

        int UserFunctionInsertList(int userID, string listRole, int createUserID, bool isAdmin); //Thêm ds quyền -> clear toàn bộ chức năng đang tồn tại
        int UserFunctionSaveMatrix(int userID, IReadOnlyCollection<UserFunction> permissions);

        //Thêm quyền chức năng cho danh sách user
        int UserFunctionInsertListByFunctionID(int functionID, string listRole, int createUserID);
        int UserFunctionDelete(int UuerID, int functionID);
        int UserFunctionDeleteList(int userID, string listFunction);
        int UserFunctionDeleteAll(int userID);
        List<UserFunction> UserFunction_GetByUserID(int userID);
        List<UserFunction> GetListUser_ByRoleFunctionID(int functionID, int isGrant);
        #endregion
    }
}
