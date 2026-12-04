using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DTO
{
    public class UserAuthenticateRequest
    {
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string ClientIP { get; set; }
        public string DeviceDetail { get; set; }
    }

    public class UserChangePasswordRequest
    {
        public int UserId { get; set; }
        public string CurrentPassword { get; set; }
        public string NewPassword { get; set; }
    }

    public class UserCheckExistsRequest
    {
        public string Email { get; set; }
        public string Phone { get; set; }
    }

    public class UserForgotPasswordRequest
    {
        public string AccountName { get; set; }
        /// <summary>
        /// Phương thức: 'SMS' (OTP) hoặc 'EMAIL' (Link)
        /// </summary>
        public string ResetMethod { get; set; } = "SMS";
    }

    public class UserGenerateTokenRequest
    {
        public int UserId { get; set; }
        public string ClientIP { get; set; }
        public string DeviceDetail { get; set; }
    }

    public class UserGetAccountInfoRequest
    {
        public int? UserId { get; set; }
        public string Username { get; set; }
    }

    public class UserLogLoginRequest
    {
        public string Username { get; set; }
        public string ClientIP { get; set; }
        public string DeviceDetail { get; set; }
        public int ResponseCode { get; set; }
        public string ResponseMessage { get; set; }
        public long? AccessTokenID { get; set; }
    }

    public class UserRegisterRequest
    {
        public string UserCode { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string PasswordHash { get; set; }
        public string Fullname { get; set; }
        public DateTime? DoB { get; set; }
        public byte Gender { get; set; }
        public string OTPCode { get; set; }
    }

    public class UserResetPasswordRequest
    {
        public int? UserId { get; set; }
        public string NewPassword { get; set; }
        public string ResetToken { get; set; }
    }

    public class UserUpdateProfileRequest
    {
        public int UserId { get; set; }
        public string Fullname { get; set; }
        public string Email { get; set; }
        public DateTime? DoB { get; set; }
        public byte? Gender { get; set; }
    }

    public class CheckTokenValidRequest
    {
        public string AccessToken { get; set; }
        public string DeviceDetail { get; set; }
    }

    public class UserSecureCodeCreateRequest
    {
        public string AccountName { get; set; }
        public int ServiceID { get; set; }
        public byte Type { get; set; } = 1;
        public byte NotifyType { get; set; } = 1;
        public short FeeSMS { get; set; } = 0;
    }

    public class UserSecureCodeVerifyRequest
    {
        public string AccountName { get; set; }
        public int ServiceID { get; set; }
        public byte Type { get; set; } = 1;
        public string SecureCode { get; set; }
    }

    public class UserVerifyEmailRequest
    {
        public string TokenValue { get; set; }
    }

    public class UserResendVerifyEmailRequest
    {
        public string Email { get; set; }
    }
}
