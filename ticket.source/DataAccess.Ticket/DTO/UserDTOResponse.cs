using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DTO
{
    public class UserDTO
    {
        public int UserID { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string AccessToken { get; set; } = string.Empty;
    }


    public class UserAuthenticateResponse : BaseActionResponse
    {
        public int UserId { get; set; }
        public string Fullname { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string AccessToken { get; set; }
        public string UserCode { get; set; }
    }

    public class UserForgotPasswordResponse : BaseActionResponse
    {
        public int UserId { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string ResetToken { get; set; }
    }

    public class UserGenerateTokenResponse
    {
        public string AccessToken { get; set; }
    }

    public class UserGetAccountInfoResponse : BaseActionResponse
    {
        public int UserId { get; set; }
        public string UserCode { get; set; } = string.Empty;
        public string Fullname { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public int UserStatus { get; set; }
        public DateTime DoB { get; set; }
        public byte Gender { get; set; }
        public DateTime CreateAt { get; set; }
    }

    public class CheckTokenValidResponse : BaseActionResponse
    {
        public int? UserId { get; set; }
        public string Fullname { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
    }

    public class UserSecureCodeCreateResponse : BaseActionResponse
    {
        public string SecureCode { get; set; }
    }

    public class UserRegisterResponse : BaseActionResponse
    {
        public string VerifyToken { get; set; }
    }

    public class UserResendVerifyEmailResponse : BaseActionResponse
    {
        public string VerifyToken { get; set; }
    }
}
