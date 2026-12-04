using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO
{
 public interface IUserDAO
 {
 GetUserListResponse GetUserList(GetUserListRequest requestData);
 GetUserByIdResponse GetUserById(GetUserByIdRequest requestData);
 InsertUserResponse InsertUser(InsertUserRequest requestData);
 BaseActionResponse UpdateUser(UpdateUserRequest requestData);
 BaseActionResponse ChangeUserStatus(ChangeUserStatusRequest requestData);
 BaseActionResponse DeleteUser(DeleteUserRequest requestData);
 BaseActionResponse ResetUserPassword(ResetUserPasswordRequest requestData);
 GetUserOrderHistoryResponse GetUserOrderHistory(GetUserOrderHistoryRequest requestData);
 BatchUpdateUserLimitResponse BatchUpdateUserLimit(BatchUpdateUserLimitRequest requestData);
 }
}
