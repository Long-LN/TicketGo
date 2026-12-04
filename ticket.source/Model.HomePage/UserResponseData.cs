using System;
using System.Collections.Generic;
using System.Text;

namespace Model.HomePage
{
    public class UserAuthenticateInfo
    {
        public int UserId { get; set; }
        public string Fullname { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string ShortAccessToken { get; set; }
        public string RefreshToken { get; set; }
    }

    public class UserAuthenticate_ResponseData
    {
        public int UserId { get; set; }
        public string Fullname { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string ShortAccessToken { get; set; }
        public string RefreshToken { get; set; }
    }

    public class UserForgotPassword_ResponseData
    {
        public int UserId { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string ResetToken { get; set; }
    }

    public class UserGenerateToken_ResponseData
    {
        public string AccessToken { get; set; }
    }

    public class UserGetAccountInfo_ResponseData
    {
        public int UserID { get; set; }
        public string UserCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public DateTime DoB { get; set; }
        public byte Gender { get; set; }
        public DateTime CreateAt { get; set; }
    }

    public class CheckTokenValid_ResponseData
    {
        public int? UserId { get; set; }
        public string Fullname { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
    }
}
