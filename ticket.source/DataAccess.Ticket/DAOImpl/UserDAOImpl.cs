using MySqlConnector;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using Lib.Utils.Attributes;
using Microsoft.Extensions.Configuration;
using System.Data;

namespace DataAccess.Ticket.DAOImpl
{
    public class UserDAOImpl : IUserDAO
    {
        private readonly IMySQLHelper dbHelper;

        public UserDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            this.dbHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        }
        public UserAuthenticateResponse Authenticate(UserAuthenticateRequest requestData)
        {
            var response = new UserAuthenticateResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Username", requestData.Username)
                .AddInput("p_PasswordHash", requestData.PasswordHash)
                .AddInput("p_ClientIP", requestData.ClientIP)
                .AddInput("p_DeviceDetail", requestData.DeviceDetail)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .AddOutput("p_UserId", MySqlDbType.Int32)
                .AddOutput("p_Fullname", MySqlDbType.VarChar, 50)
                .AddOutput("p_Email", MySqlDbType.VarChar, 100)
                .AddOutput("p_Phone", MySqlDbType.VarChar, 16)
                .AddOutput("p_AccessToken", MySqlDbType.VarChar, 100)
                .AddOutput("p_UserCode", MySqlDbType.VarChar, 50)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_User_Authenticate", pars);

            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

            if (response.ResponseCode > 0)
            {
                response.UserId = pars.GetValue<int>("p_UserId");
                response.Fullname = pars.GetValue<string>("p_Fullname");
                response.Email = pars.GetValue<string>("p_Email");
                response.Phone = pars.GetValue<string>("p_Phone");
                response.AccessToken = pars.GetValue<string>("p_AccessToken");
                response.UserCode = pars.GetValue<string>("p_UserCode");
            }
            return response;
        }

        public BaseActionResponse ChangePassword(UserChangePasswordRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_UserId", requestData.UserId)
                .AddInput("p_CurrentPassword", requestData.CurrentPassword)
                .AddInput("p_NewPassword", requestData.NewPassword)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_User_ChangePassword", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }
        [LogParameter]
        public BaseActionResponse CheckExists(UserCheckExistsRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Email", requestData.Email is null ? DBNull.Value : (object)requestData.Email)
                .AddInput("p_Phone", requestData.Phone is null ? DBNull.Value : (object)requestData.Phone)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_User_CheckExists", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }
        [LogParameter]
        public UserForgotPasswordResponse ForgotPassword(UserForgotPasswordRequest requestData)
        {
            var response = new UserForgotPasswordResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_AccountName", requestData.AccountName)
                .AddInput("p_ResetMethod", requestData.ResetMethod)
                .AddOutput("p_UserId", MySqlDbType.Int32)
                .AddOutput("p_Email", MySqlDbType.VarChar, 100)
                .AddOutput("p_Phone", MySqlDbType.VarChar, 16)
                .AddOutput("p_ResetToken", MySqlDbType.VarChar, 100)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_User_ForgotPassword", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

            if (response.ResponseCode > 0)
            {
                response.UserId = pars.GetValue<int>("p_UserId");
                response.Email = pars.GetValue<string>("p_Email");
                response.Phone = pars.GetValue<string>("p_Phone");
                response.ResetToken = pars.GetValue<string>("p_ResetToken");
            }
            return response;
        }
        [LogParameter]
        public UserGenerateTokenResponse GenerateToken(UserGenerateTokenRequest requestData)
        {
            var response = new UserGenerateTokenResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_UserId", requestData.UserId)
                .AddInput("p_ClientIP", requestData.ClientIP)
                .AddInput("p_DeviceDetail", requestData.DeviceDetail)
                .AddOutput("p_AccessToken", MySqlDbType.VarChar, 100)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_User_GenerateToken", pars);
            response.AccessToken = pars.GetValue<string>("p_AccessToken");
            return response;
        }
        [LogParameter]
        public UserGetAccountInfoResponse GetAccountInfo(UserGetAccountInfoRequest requestData)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_UserId", requestData.UserId)
                .AddInput("p_UserCode", "")
                .AddInput("p_Username", requestData.Username)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var response = dbHelper.GetInstanceSP<UserGetAccountInfoResponse>("SP_B2C_GetMyProfile", pars) ?? new();
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }
        [LogParameter]
        public void LogLogin(UserLogLoginRequest requestData)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Username", requestData.Username)
                .AddInput("p_ClientIP", requestData.ClientIP)
                .AddInput("p_DeviceDetail", requestData.DeviceDetail)
                .AddInput("p_ResponseCode", requestData.ResponseCode)
                .AddInput("p_ResponseMessage", requestData.ResponseMessage)
                .AddInput("p_AccessTokenID", requestData.AccessTokenID)
                .Build();

            // SP này không có tham số OUTPUT
            dbHelper.ExecuteNonQuerySP("SP_User_LogLogin", pars);
        }
        [LogParameter]
        public UserRegisterResponse Register(UserRegisterRequest requestData)
        {
            var response = new UserRegisterResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_UserCode", requestData.UserCode)
                .AddInput("p_Email", requestData.Email)
                .AddInput("p_Phone", requestData.Phone)
                .AddInput("p_PasswordHash", requestData.PasswordHash)
                .AddInput("p_Fullname", requestData.Fullname)
                .AddInput("p_DoB", requestData.DoB ?? (object)DBNull.Value)
                .AddInput("p_Gender", requestData.Gender)
                .AddInput("p_OTPCode", requestData.OTPCode)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 510)
                .AddOutput("p_VerifyToken", MySqlDbType.VarChar, 100)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_User_Register", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            response.VerifyToken = pars.GetValue<string>("p_VerifyToken") ?? "";
            return response;
        }
        [LogParameter]
        public BaseActionResponse ResetPassword(UserResetPasswordRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_UserId", requestData.UserId)
                .AddInput("p_NewPassword", requestData.NewPassword)
                .AddInput("p_ResetToken", requestData.ResetToken)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_User_ResetPassword", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }
        [LogParameter]
        public BaseActionResponse UpdateProfile(UserUpdateProfileRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_UserId", requestData.UserId)
                .AddInput("p_Fullname", requestData.Fullname)
                .AddInput("p_Email", requestData.Email)
                .AddInput("p_DoB", requestData.DoB)
                .AddInput("p_Gender", requestData.Gender)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_User_UpdateProfile", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }

        [LogParameter]
        public UserSecureCodeCreateResponse SecureCodeCreate(UserSecureCodeCreateRequest requestData)
        {
            var response = new UserSecureCodeCreateResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_AccountName", requestData.AccountName)
                .AddInput("p_ServiceID", requestData.ServiceID)
                .AddInput("p_Type", requestData.Type)
                .AddInput("p_NotifyType", requestData.NotifyType)
                .AddInput("p_FeeSMS", requestData.FeeSMS)
                .AddOutput("p_SecureCode", MySqlDbType.VarChar, 6)
                .AddOutput("p_ResponseStatus", MySqlDbType.Int32)
                .AddOutput("p_ResponseDesc", MySqlDbType.VarChar, 500)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_SecureCode_Create", pars);

            response.ResponseCode = pars.GetValue<int>("p_ResponseStatus");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseDesc") ?? "";

            if (response.ResponseCode >= 0)
            {
                response.SecureCode = pars.GetValue<string>("p_SecureCode");
            }

            return response;
        }
        [LogParameter]
        public BaseActionResponse SecureCodeVerify(UserSecureCodeVerifyRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_AccountName", requestData.AccountName)
                .AddInput("p_ServiceID", requestData.ServiceID)
                .AddInput("p_Type", requestData.Type)
                .AddInput("p_SecureCode", requestData.SecureCode)
                .AddOutput("p_ResponseStatus", MySqlDbType.Int32)
                .AddOutput("p_ResponseDesc", MySqlDbType.VarChar, 500)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_SecureCode_VerifyOTP", pars);

            response.ResponseCode = pars.GetValue<int>("p_ResponseStatus");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseDesc") ?? "";
            response.ResponseMessage = response.ResponseCode switch
            {
                1 => "Xác thực thành công.",
                -1 => "Mã xác thực không đúng",
                -4 => "Mã xác thực đã được sử dụng",
                -5 => "Mã xác thực đã hết hạn",
                -99 => "Lỗi phát sinh do hệ thống",
                -600 => "Thông số nhập liệu không hợp lệ",
                _ => response.ResponseMessage
            };
            return response;
        }
        [LogParameter]
        public CheckTokenValidResponse CheckTokenValid(CheckTokenValidRequest requestData)
        {
            var response = new CheckTokenValidResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_AccessToken", requestData.AccessToken)
                .AddInput("p_DeviceDetail", requestData.DeviceDetail)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .AddOutput("p_UserId", MySqlDbType.Int32)
                .AddOutput("p_Fullname", MySqlDbType.VarChar, 50)
                .AddOutput("p_Email", MySqlDbType.VarChar, 100)
                .AddOutput("p_Phone", MySqlDbType.VarChar, 16)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_AccessTokens_CheckValid", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

            if (response.ResponseCode > 0)
            {
                response.UserId = pars.GetValue<int>("p_UserId");
                response.Fullname = pars.GetValue<string>("p_Fullname");
                response.Email = pars.GetValue<string>("p_Email");
                response.Phone = pars.GetValue<string>("p_Phone");
            }
            return response;
        }

        [LogParameter]
        public BaseActionResponse VerifyEmail(UserVerifyEmailRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_TokenValue", requestData.TokenValue)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_User_VerifyEmail", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }

        [LogParameter]
        public UserResendVerifyEmailResponse ResendVerifyEmail(UserResendVerifyEmailRequest requestData)
        {
            var response = new UserResendVerifyEmailResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Email", requestData.Email)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .AddOutput("p_VerifyToken", MySqlDbType.VarChar, 100)
                .Build();

            dbHelper.ExecuteNonQuerySP("SP_User_ResendVerifyEmail", pars);
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            response.VerifyToken = pars.GetValue<string>("p_VerifyToken") ?? "";
            return response;
        }

    }
}
