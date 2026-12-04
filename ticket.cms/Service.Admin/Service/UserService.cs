using APIClient.LibraryAPIs.IAPIClient;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Utility;
using Model.Admin;
using Service.Admin.IService;
using Service.Admin.Helper;
using Microsoft.Extensions.Configuration;
using SecurityRequest = APIClient.LibraryAPIs.Models.ClientRequest;

namespace Service.Admin.Service
{
    public class UserService : IUserService
    {
        private const string DefaultCreatedBy = "ADMIN_CMS";
        private const string PasswordHashingServiceName = "Ticket";
        private static bool IsLocal => Config.configuration.GetValue<bool>("Ticket:Local:Enabled");

        private readonly IUserDAO userDAO;
        private readonly ISecurityClient securityClient;

        public UserService(IUserDAO userDAO, ISecurityClient securityClient)
        {
            this.userDAO = userDAO;
            this.securityClient = securityClient;
        }

        public async Task<DataResponsive<UserGetList_ResponseData>> GetListUser(UserGetList_RequestData requestData)
        {
            var responseData = new DataResponsive<UserGetList_ResponseData>();
            var returnData = new UserGetList_ResponseData();
            if (!IsLocal)
            {
                NLogLogger.LogInfo($"requestData: {requestData}");
            }

            try
            {
                var daoReq = new GetUserListRequest
                {
                    Keyword = requestData.Keyword,
                    UserStatus = requestData.UserStatus,
                    FromDate = requestData.FromDate,
                    ToDate = requestData.ToDate,
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                };

                var daoRes = userDAO.GetUserList(daoReq);
                returnData.Users = daoRes.Users;
                returnData.TotalRecords = daoRes.TotalRecords;
                responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);

                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer service failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                responseData.returnData(EResponseCode.EXCEPTION);
                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
        }

        public async Task<DataResponsive<UserGetById_ResponseData>> GetUserById(UserGetById_RequestData requestData)
        {
            var responseData = new DataResponsive<UserGetById_ResponseData>();
            var returnData = new UserGetById_ResponseData();
            if (!IsLocal)
            {
                NLogLogger.LogInfo($"requestData: {requestData}");
            }

            try
            {
                var daoReq = new GetUserByIdRequest { UserId = requestData.UserId };
                var daoRes = userDAO.GetUserById(daoReq);
                returnData.UserInfo = daoRes.UserInfo;
                returnData.OrderSummary = daoRes.OrderSummary;
                returnData.RecentOrders = daoRes.RecentOrders;
                responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);

                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer service failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                responseData.returnData(EResponseCode.EXCEPTION);
                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
        }

        public async Task<DataResponsive<UserInsert_ResponseData>> InsertUser(UserInsert_RequestData requestData)
        {
            var responseData = new DataResponsive<UserInsert_ResponseData>();
            var returnData = new UserInsert_ResponseData();
            if (!IsLocal)
            {
                NLogLogger.LogInfo($"requestData: {requestData}");
            }

            try
            {
                if (IsLocal)
                {
                    var validation = LocalCustomerValidation.ValidateProfile(requestData.Email, requestData.Phone, requestData.Fullname, requestData.DoB, requestData.Gender, requestData.MaxTicketPerOrder);
                    if (validation != null)
                    {
                        return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, validation);
                    }
                    if (requestData.Password == null || requestData.Password.Length < 6 || requestData.Password.Length > 128)
                    {
                        return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Mật khẩu phải có từ 6 đến 128 ký tự.");
                    }
                }
                if (string.IsNullOrWhiteSpace(requestData.Password))
                {
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Mật khẩu không hợp lệ.");
                    if (!IsLocal)
                    {
                        NLogLogger.LogInfo($"responseData: {responseData}");
                    }
                    return responseData;
                }

                var userCode = Guid.NewGuid().ToString();
                var passwordHash = await HashPasswordAsync(requestData.Password, userCode);
                if (string.IsNullOrWhiteSpace(passwordHash))
                {
                    responseData.returnData(EResponseCode.FAIL, "Không thể mã hóa mật khẩu.");
                    if (!IsLocal)
                    {
                        NLogLogger.LogInfo($"responseData: {responseData}");
                    }
                    return responseData;
                }

                var daoReq = new InsertUserRequest
                {
                    UserCode = userCode,
                    Email = requestData.Email,
                    Password = passwordHash,
                    Fullname = requestData.Fullname,
                    Phone = requestData.Phone,
                    DoB = requestData.DoB,
                    Gender = requestData.Gender,
                    MaxTicketPerOrder = requestData.MaxTicketPerOrder,
                    CreatedBy = (string.IsNullOrWhiteSpace(requestData.CreatedBy) ? DefaultCreatedBy : requestData.CreatedBy.Trim())
                };

                var daoRes = userDAO.InsertUser(daoReq);
                returnData.NewUserId = daoRes.NewUserId;
                responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);

                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer service failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                responseData.returnData(EResponseCode.EXCEPTION);
                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
        }

        public async Task<DataResponsive> UpdateUser(UserUpdate_RequestData requestData)
        {
            var responseData = new DataResponsive();
            if (!IsLocal)
            {
                NLogLogger.LogInfo($"requestData: {requestData}");
            }

            try
            {
                if (IsLocal)
                {
                    var validation = LocalCustomerValidation.ValidateProfile(requestData.Email, requestData.Phone, requestData.Fullname, requestData.DoB, requestData.Gender, requestData.MaxTicketPerOrder);
                    if (validation != null)
                    {
                        return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, validation);
                    }
                    if (!string.IsNullOrEmpty(requestData.Password) && (string.IsNullOrWhiteSpace(requestData.Password) || requestData.Password.Length < 6 || requestData.Password.Length > 128))
                    {
                        return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Mật khẩu phải có từ 6 đến 128 ký tự.");
                    }
                }
                var passwordHash = string.Empty;
                var userCode = string.Empty;
                if (!string.IsNullOrWhiteSpace(requestData.Password))
                {
                    var userLookup = userDAO.GetUserById(new GetUserByIdRequest { UserId = requestData.UserId });
                    userCode = userLookup.UserInfo?.UserCode ?? string.Empty;
                    if (userLookup.ResponseCode <= 0)
                    {
                        responseData.returnData(EResponseCode.FAIL, "Không tìm thấy khách hàng.");
                        return responseData;
                    }

                    if (string.IsNullOrWhiteSpace(userCode))
                    {
                        responseData.returnData(EResponseCode.FAIL, "Không tìm thấy mã người dùng để mã hóa mật khẩu.");
                        return responseData;
                    }

                    passwordHash = await HashPasswordAsync(requestData.Password, userCode) ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(passwordHash))
                    {
                        responseData.returnData(EResponseCode.FAIL, "Không thể mã hóa mật khẩu.");
                        return responseData;
                    }
                }

                var daoReq = new UpdateUserRequest
                {
                    UserId = requestData.UserId,
                    UserCode = userCode,
                    Email = requestData.Email,
                    Fullname = requestData.Fullname,
                    Phone = requestData.Phone,
                    DoB = requestData.DoB,
                    Gender = requestData.Gender,
                    MaxTicketPerOrder = requestData.MaxTicketPerOrder,
                    Password = passwordHash,
                    ModifiedBy = (string.IsNullOrWhiteSpace(requestData.ModifiedBy) ? DefaultCreatedBy : requestData.ModifiedBy.Trim())
                };

                var daoRes = userDAO.UpdateUser(daoReq);
                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);

                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer service failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                responseData.returnData(EResponseCode.EXCEPTION);
                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
        }

        public async Task<DataResponsive> ChangeUserStatus(UserChangeStatus_RequestData requestData)
        {
            var responseData = new DataResponsive();
            if (!IsLocal)
            {
                NLogLogger.LogInfo($"requestData: {requestData}");
            }

            try
            {
                var daoReq = new ChangeUserStatusRequest
                {
                    UserId = requestData.UserId,
                    UserStatus = requestData.UserStatus,
                    Actor = requestData.UpdatedBy
                };

                var daoRes = userDAO.ChangeUserStatus(daoReq);
                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);

                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer service failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                responseData.returnData(EResponseCode.EXCEPTION);
                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
        }

        public async Task<DataResponsive> DeleteUser(UserDelete_RequestData requestData)
        {
            var responseData = new DataResponsive();
            if (!IsLocal)
            {
                NLogLogger.LogInfo($"requestData: {requestData}");
            }

            try
            {
                var daoReq = new DeleteUserRequest
                {
                    UserId = requestData.UserId,
                    Reason = requestData.Reason,
                    DeletedBy = (string.IsNullOrWhiteSpace(requestData.DeletedBy) ? DefaultCreatedBy : requestData.DeletedBy.Trim())
                };

                var daoRes = userDAO.DeleteUser(daoReq);
                if (!IsLocal && daoRes.ResponseCode == -2)
                {
                    daoRes.ResponseMessage = "Tài khoản đã phát sinh giao dịch";
                }
                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);

                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer service failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                responseData.returnData(EResponseCode.EXCEPTION);
                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
        }

        public async Task<DataResponsive> ResetUserPassword(UserResetPassword_RequestData requestData)
        {
            var responseData = new DataResponsive();
            if (!IsLocal)
            {
                NLogLogger.LogInfo($"requestData: {requestData}");
            }

            try
            {
                if (IsLocal && (requestData.NewPassword == null || requestData.NewPassword.Length < 6 || requestData.NewPassword.Length > 128))
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Mật khẩu phải có từ 6 đến 128 ký tự.");
                }
                if (string.IsNullOrWhiteSpace(requestData.NewPassword))
                {
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Mật khẩu mới không hợp lệ.");
                    if (!IsLocal)
                    {
                        NLogLogger.LogInfo($"responseData: {responseData}");
                    }
                    return responseData;
                }

                var userLookup = userDAO.GetUserById(new GetUserByIdRequest { UserId = requestData.UserId });
                if (userLookup.ResponseCode <= 0)
                {
                    responseData.returnData(
                        userLookup.ResponseCode == 0 ? EResponseCode.FAIL.Id : userLookup.ResponseCode,
                        string.IsNullOrWhiteSpace(userLookup.ResponseMessage)
                            ? "Không tìm thấy khách hàng để đổi mật khẩu."
                            : userLookup.ResponseMessage);
                    if (!IsLocal)
                    {
                        NLogLogger.LogInfo($"responseData: {responseData}");
                    }
                    return responseData;
                }

                if (userLookup.UserInfo == null)
                {
                    responseData.returnData(EResponseCode.FAIL, "Không tìm thấy thông tin khách hàng.");
                    if (!IsLocal)
                    {
                        NLogLogger.LogInfo($"responseData: {responseData}");
                    }
                    return responseData;
                }

                if (string.IsNullOrWhiteSpace(userLookup.UserInfo.UserCode))
                {
                    responseData.returnData(EResponseCode.FAIL, "Không tìm thấy mã người dùng để mã hóa mật khẩu.");
                    if (!IsLocal)
                    {
                        NLogLogger.LogInfo($"responseData: {responseData}");
                    }
                    return responseData;
                }

                var passwordHash = await HashPasswordAsync(requestData.NewPassword, userLookup.UserInfo.UserCode);
                if (string.IsNullOrWhiteSpace(passwordHash))
                {
                    responseData.returnData(EResponseCode.FAIL, "Không thể mã hóa mật khẩu mới.");
                    if (!IsLocal)
                    {
                        NLogLogger.LogInfo($"responseData: {responseData}");
                    }
                    return responseData;
                }

                var daoReq = new ResetUserPasswordRequest
                {
                    UserId = requestData.UserId,
                    NewPasswordHash = passwordHash,
                    Actor = requestData.UpdatedBy
                };

                var daoRes = userDAO.ResetUserPassword(daoReq);
                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);

                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer service failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                responseData.returnData(EResponseCode.EXCEPTION);
                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
        }

        public async Task<DataResponsive<UserGetOrderHistory_ResponseData>> GetUserOrderHistory(UserGetOrderHistory_RequestData requestData)
        {
            var responseData = new DataResponsive<UserGetOrderHistory_ResponseData>();
            var returnData = new UserGetOrderHistory_ResponseData();
            if (!IsLocal)
            {
                NLogLogger.LogInfo($"requestData: {requestData}");
            }

            try
            {
                var daoReq = new GetUserOrderHistoryRequest
                {
                    UserId = requestData.UserId,
                    Status = requestData.Status,
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                };

                var daoRes = userDAO.GetUserOrderHistory(daoReq);
                returnData.Orders = daoRes.Orders;
                returnData.TotalRecords = daoRes.TotalRecords;
                responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);

                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer service failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                responseData.returnData(EResponseCode.EXCEPTION);
                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
        }

        public async Task<DataResponsive> BatchUpdateUserLimit(UserBatchUpdateLimit_RequestData requestData)
        {
            var responseData = new DataResponsive();
            if (!IsLocal)
            {
                NLogLogger.LogInfo($"requestData: {requestData}");
            }

            try
            {
                if (IsLocal && (!requestData.MaxTicketPerOrder.HasValue || requestData.MaxTicketPerOrder.Value <= 0))
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Hạn mức phải là số nguyên dương.");
                }
                if (requestData.UserIds == null || requestData.UserIds.Count == 0)
                {
                    responseData.returnData(EResponseCode.FAIL, "Danh sách khách hàng không được để trống");
                    if (!IsLocal)
                    {
                        NLogLogger.LogInfo($"responseData: {responseData}");
                    }
                    return responseData;
                }

                var daoReq = new BatchUpdateUserLimitRequest
                {
                    UserIds = requestData.UserIds,
                    MaxTicketPerOrder = requestData.MaxTicketPerOrder,
                    UpdatedBy = (string.IsNullOrWhiteSpace(requestData.UpdatedBy) ? DefaultCreatedBy : requestData.UpdatedBy.Trim())
                };

                var daoRes = userDAO.BatchUpdateUserLimit(daoReq);
                var message = !string.IsNullOrWhiteSpace(daoRes.ResponseMessage)
                    ? daoRes.ResponseMessage
                    : (daoRes.ResponseCode == 1 ? $"Cập nhật giới hạn vé thành công ({daoRes.UpdatedCount} tài khoản)" : "Cập nhật giới hạn vé thất bại");

                responseData.returnData(daoRes.ResponseCode, message);
                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer service failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                responseData.returnData(EResponseCode.EXCEPTION);
                if (!IsLocal)
                {
                    NLogLogger.LogInfo($"responseData: {responseData}");
                }
                return responseData;
            }
        }

        private async Task<string?> HashPasswordAsync(string rawPassword, string userCode)
        {
            if (IsLocal)
            {
                return LocalCustomerPassword.Hash(rawPassword);
            }
            if (string.IsNullOrWhiteSpace(rawPassword) || string.IsNullOrWhiteSpace(userCode))
            {
                return null;
            }

            var md5Password = Encrypt.MD5(rawPassword.Trim());
            if (string.IsNullOrWhiteSpace(md5Password))
            {
                return null;
            }

            var encryptedPassword = await securityClient.EncryptPassword(new SecurityRequest.LibraryAPIs.EncryptPassword
            {
                ServiceName = PasswordHashingServiceName,
                UserName = userCode.Trim(),
                Password = md5Password
            });

            if (string.IsNullOrWhiteSpace(encryptedPassword))
            {
                // Fallback for dev/testing when Library API is down
                return md5Password;
            }

            return encryptedPassword.Trim();
        }
    }
}
