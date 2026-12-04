using DataAccess.Ticket.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccess.Ticket.DAO
{
    public interface IUserDAO
    {
        UserAuthenticateResponse Authenticate(UserAuthenticateRequest requestData);
        BaseActionResponse ChangePassword(UserChangePasswordRequest requestData);
        BaseActionResponse CheckExists(UserCheckExistsRequest requestData);
        CheckTokenValidResponse CheckTokenValid(CheckTokenValidRequest requestData);
        UserForgotPasswordResponse ForgotPassword(UserForgotPasswordRequest requestData);
        UserGenerateTokenResponse GenerateToken(UserGenerateTokenRequest requestData);
        UserGetAccountInfoResponse GetAccountInfo(UserGetAccountInfoRequest requestData);
        void LogLogin(UserLogLoginRequest requestData);
        UserRegisterResponse Register(UserRegisterRequest requestData);
        BaseActionResponse ResetPassword(UserResetPasswordRequest requestData);
        BaseActionResponse UpdateProfile(UserUpdateProfileRequest requestData);
        UserSecureCodeCreateResponse SecureCodeCreate(UserSecureCodeCreateRequest requestData);
        BaseActionResponse SecureCodeVerify(UserSecureCodeVerifyRequest requestData);
        BaseActionResponse VerifyEmail(UserVerifyEmailRequest requestData);
        UserResendVerifyEmailResponse ResendVerifyEmail(UserResendVerifyEmailRequest requestData);
    }
}
