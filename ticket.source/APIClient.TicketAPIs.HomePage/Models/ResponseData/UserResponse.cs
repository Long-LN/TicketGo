using System;
using System.Collections.Generic;
using System.Text;

namespace APIClient.TicketAPIs.HomePage.Models
{
    public partial class ClientResponse
    {
        public partial class CircusAPIs
        {
            public class UserAuthenticate
            {
                public int UserId { get; set; }
                public string Fullname { get; set; }
                public string Email { get; set; }
                public string Phone { get; set; }
                public string ShortAccessToken { get; set; }
                public string RefreshToken { get; set; }
            }

            public class UserForgotPassword
            {
                public int UserId { get; set; }
                public string Email { get; set; }
                public string Phone { get; set; }
                public string ResetToken { get; set; }
            }

            public class UserGenerateToken
            {
                public string AccessToken { get; set; }
            }

            public class UserGetAccountInfo
            {
                public int OutUserId { get; set; }
                public string PasswordHash { get; set; }
                public string Fullname { get; set; }
                public string Email { get; set; }
                public string Phone { get; set; }
                public int UserStatus { get; set; }
            }

            public class CheckTokenValid
            {
                public int? UserId { get; set; }
                public string Fullname { get; set; }
                public string Email { get; set; }
                public string Phone { get; set; }
            }

            public class UserSecureBase
            {
                public string SignNextStep { get; set; }
                public string SecureInfo { get; set; }
                public string AsteriskNumber { get; set; }
                public int SecureTypeID { get; set; }
                public string RequestID { get; set; }
            }
        }
    }
}
