using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Lib.Utils.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace APIClient.TicketAPIs.HomePage.IAPIClient
{
    public interface IUserClient
    {
        Task<DataResponsive<ClientResponse.CircusAPIs.UserAuthenticate>> Authenticate(ClientRequest.CircusAPIs.UserAuthenticate requestData);
        Task<DataResponsive> ChangePassword(ClientRequest.CircusAPIs.UserChangePassword requestData);
        Task<DataResponsive> CheckExists(ClientRequest.CircusAPIs.UserCheckExists requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.UserAuthenticate>> RefeshToken(ClientRequest.CircusAPIs.CheckTokenValid requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.UserForgotPassword>> ForgotPassword(ClientRequest.CircusAPIs.UserForgotPassword requestData);
        Task<ClientResponse.CircusAPIs.UserGetAccountInfo> GetAccountInfo(ClientRequest.CircusAPIs.UserGetAccountInfo requestData);
        Task<DataResponsive> LogLogin(ClientRequest.CircusAPIs.UserLogLogin requestData);
        Task<DataResponsive<ClientResponse.CircusAPIs.UserSecureBase>> Register(ClientRequest.CircusAPIs.UserRegister requestData);
        Task<DataResponsive> ResetPassword(ClientRequest.CircusAPIs.UserResetPassword requestData);
        Task<DataResponsive> UpdateProfile(ClientRequest.CircusAPIs.UserUpdateProfile requestData);
        Task<DataResponsive> VerifyEmail(ClientRequest.CircusAPIs.UserVerifyEmail requestData);
        Task<DataResponsive> ResendVerifyEmail(ClientRequest.CircusAPIs.UserResendVerifyEmail requestData);
        Task<DataResponsive> ResendOTP(ClientRequest.CircusAPIs.UserResendOTP requestData);
    }
}
