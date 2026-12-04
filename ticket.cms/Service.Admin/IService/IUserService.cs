using Lib.Utils;
using Lib.Utils.Models;
using Model.Admin;

namespace Service.Admin.IService
{
 public interface IUserService
 {
 Task<DataResponsive<UserGetList_ResponseData>> GetListUser(UserGetList_RequestData requestData);
 Task<DataResponsive<UserGetById_ResponseData>> GetUserById(UserGetById_RequestData requestData);
 Task<DataResponsive<UserInsert_ResponseData>> InsertUser(UserInsert_RequestData requestData);
 Task<DataResponsive> UpdateUser(UserUpdate_RequestData requestData);
 Task<DataResponsive> ChangeUserStatus(UserChangeStatus_RequestData requestData);
 Task<DataResponsive> DeleteUser(UserDelete_RequestData requestData);
 Task<DataResponsive> ResetUserPassword(UserResetPassword_RequestData requestData);
 Task<DataResponsive<UserGetOrderHistory_ResponseData>> GetUserOrderHistory(UserGetOrderHistory_RequestData requestData);
 Task<DataResponsive> BatchUpdateUserLimit(UserBatchUpdateLimit_RequestData requestData);
 }
}
