using Lib.Utils;
using Model.HomePage;

namespace Service.HomePage.IService
{
    public interface IUserService
    {
        Task<DataResponsive<UserAuthenticate_ResponseData>> Authenticate(UserAuthenticate_RequestData requestData);
        Task<DataResponsive> ChangePassword(UserChangePassword_RequestData requestData);
        Task<DataResponsive> CheckExists(UserCheckExists_RequestData requestData);
        Task<DataResponsive<CheckTokenValid_ResponseData>> CheckTokenValid(CheckTokenValid_RequestData requestData);
        Task<DataResponsive<UserForgotPassword_ResponseData>> ForgotPassword(UserForgotPassword_RequestData requestData);
        Task<DataResponsive<UserGenerateToken_ResponseData>> GenerateToken(UserGenerateToken_RequestData requestData);
        Task<DataResponsive<UserGetAccountInfo_ResponseData>> GetAccountInfo(UserGetAccountInfo_RequestData requestData);
        Task<DataResponsive> LogLogin(UserLogLogin_RequestData requestData);
        Task<DataResponsive<UserSecureBase_ResponseData>> Register(UserRegister_RequestData requestData);
        Task<DataResponsive> ResendOTP(UserResendOTP_RequestData requestData);
        Task<DataResponsive> ResetPassword(UserResetPassword_RequestData requestData);
        Task<DataResponsive> UpdateProfile(UserUpdateProfile_RequestData requestData);
        Task<DataResponsive> VerifyEmail(UserVerifyEmail_RequestData requestData);
        Task<DataResponsive> ResendVerifyEmail(UserResendVerifyEmail_RequestData requestData);
    }
}
