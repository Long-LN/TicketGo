using Lib.Utils.Attributes.Validate;
using Lib.Utils.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Model.HomePage
{
    public class UserSecureBase_ResponseData
    {
        /// <summary>
        /// Sign để truyền lên Step sau. Hết hạn sau 5 phút
        /// </summary>
        public string SignNextStep { get; set; }
        /// <summary>
        /// Thông tin bảo mật (Email, SĐT,...)
        /// </summary>
        public string SecureInfo { get; set; }
        /// <summary>
        /// Số tổng đài trả về từ api voice
        /// </summary>
        public string AsteriskNumber { get; set; }
        /// <summary>
        /// ID loại bảo mật
        /// </summary>
        public int SecureTypeID { get; set; }
        /// <summary>
        /// RequestID để truyền lên Step sau. (Bắt buộc)
        /// </summary>
        public string RequestID { get; set; }
    }
    public class UserAuthenticate_RequestData
    {
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string? ClientIP { get; set; }
        public string DeviceDetail { get; set; }
    }

    public class UserChangePassword_RequestData
    {
        public long UserId { get; set; }
        public string CurrentPassword { get; set; }
        public string NewPassword { get; set; }
    }

    public class UserCheckExists_RequestData
    {
        public string Email { get; set; }
        public string Phone { get; set; }
    }

    public class UserForgotPassword_RequestData
    {
        public string AccountName { get; set; }
        public string SecudeCode { get; set; }
        /// <summary>
        /// Phương thức: 'SMS' (OTP) hoặc 'EMAIL' (Link)
        /// </summary>
        public UserForgotPasswordMethod ResetMethod { get; set; } = UserForgotPasswordMethod.SMS;
    }

    public class UserGenerateToken_RequestData
    {
        public int UserId { get; set; }
        public string ClientIP { get; set; }
        public string DeviceDetail { get; set; }
    }

    public class UserGetAccountInfo_RequestData
    {
        public int? UserId { get; set; }
        public string Username { get; set; }
    }

    public class UserLogLogin_RequestData
    {
        public string Username { get; set; }
        public string ClientIP { get; set; }
        public string DeviceDetail { get; set; }
        public int ResponseCode { get; set; }
        public string ResponseMessage { get; set; }
        public long? AccessTokenID { get; set; }
    }

    public class UserRegister_RequestData : RequestData
    {
        public string Email { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        public string Phone { get; set; }
        [RequiredByStep(3, ErrorMessage = "Vui lòng nhập mật khẩu")]
        public string PasswordHash { get; set; }
        [RequiredByStep(3, ErrorMessage = "Vui lòng nhập họ tên")]
        public string Fullname { get; set; }
        public DateTime? DoB { get; set; }
        public byte Gender { get; set; }
        [RequiredByStep(2, ErrorMessage = "Vui lòng nhập mã OTP")]
        public string OTPCode { get; set; }
        [Range(1, 3)]
        public int Step { get; set; } = 1;
        [RequiredByStep(2, 3, ErrorMessage = "Chữ ký không hợp lệ hoặc hết hạn")]
        [DataSign("RequestID", "Phone", "Step", ExpiredSecond = 300, ExtendDatasign = "Register", KeyConfigName = "KeySignNextStep")]
        public string Sign { get; set; } = string.Empty;
    }

    public class UserResetPassword_RequestData
    {
        public string Username { get; set; }
        public string NewPassword { get; set; }
        public string ResetToken { get; set; }
    }

    public class UserUpdateProfile_RequestData
    {
        public int UserId { get; set; }
        public string Fullname { get; set; }
        public string Email { get; set; }
        public DateTime? DoB { get; set; }
        public byte? Gender { get; set; }
    }

    public class CheckTokenValid_RequestData
    {
        public int UserId { get; set; }
        public string AccessToken { get; set; }
        public string DeviceDetail { get; set; }
    }

    public class SMSOTPPartner_ResponseData
    {
        public int ResponseCode { get; set; }
        public string DataInfo { get; set; }
        public int Status { get; set; }
        public string Description { get; set; }
        public string Signature { get; set; }

    }
    public class UserVerifyEmail_RequestData
    {
        public string TokenValue { get; set; }
    }

    public class UserResendOTP_RequestData
    {
        public string AccountName { get; set; }
        /// <summary>
        /// 2. Đăng ký, 103. Quên mật khẩu
        /// </summary>
        public int ServiceID { get; set; }
    }

    public class UserResendVerifyEmail_RequestData
    {
        public string AccountName { get; set; }
    }

    public enum UserForgotPasswordMethod
    {
        SMS,
        EMAIL
    }
}
