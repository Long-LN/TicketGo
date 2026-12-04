using Model.HomePage;

namespace APIClient.TicketAPIs.HomePage.Models
{
    public partial class ClientRequest
    {
        public partial class CircusAPIs
        {
            public class UserAuthenticate
            {
                public string Username { get; set; }
                public string PasswordHash { get; set; }
                public string ClientIP { get; set; }
                public string DeviceDetail { get; set; }
            }

            public class UserChangePassword
            {
                public int UserId { get; set; }
                public string CurrentPassword { get; set; }
                public string NewPassword { get; set; }
            }

            public class UserCheckExists
            {
                public string Email { get; set; }
                public string Phone { get; set; }
            }

            public class UserForgotPassword
            {
                public string AccountName { get; set; }
                public string SecudeCode { get; set; }
                public UserForgotPasswordMethod ResetMethod { get; set; } = UserForgotPasswordMethod.SMS;
            }

            public class UserGenerateToken
            {
                public int UserId { get; set; }
                public string ClientIP { get; set; }
                public string DeviceDetail { get; set; }
            }

            public class UserGetAccountInfo
            {
                public int? UserId { get; set; }
                public string Username { get; set; }
            }

            public class UserLogLogin
            {
                public string Username { get; set; }
                public string ClientIP { get; set; }
                public string DeviceDetail { get; set; }
                public int ResponseCode { get; set; }
                public string ResponseMessage { get; set; }
                public long? AccessTokenID { get; set; }
            }

            public class UserRegister
            {
                public string Email { get; set; }
                public string Phone { get; set; }
                public string PasswordHash { get; set; }
                public string Fullname { get; set; }
                public DateTime? DoB { get; set; }
                public byte Gender { get; set; }
                public string OTPCode { get; set; }
                public string RequestID { get; set; }
                public int Step { get; set; } = 1;
                public string Sign { get; set; } = string.Empty;
            }

            public class UserResetPassword
            {
                public string Username { get; set; }
                public string NewPassword { get; set; }
                public string ResetToken { get; set; }
            }

            public class UserUpdateProfile
            {
                public int UserId { get; set; }
                public string Fullname { get; set; }
                public string Email { get; set; }
                public DateTime? DoB { get; set; }
                public byte? Gender { get; set; }
            }

            public class CheckTokenValid
            {
                public int UserId { get; set; }
                public string AccessToken { get; set; }
                public string DeviceDetail { get; set; }
            }

            public class UserVerifyEmail
            {
                public string TokenValue { get; set; }
            }

            public class UserResendOTP
            {
                public string AccountName { get; set; }
                public int ServiceID { get; set; }
            }

            public class UserResendVerifyEmail
            {
                public string AccountName { get; set; }
            }
        }
    }
}
