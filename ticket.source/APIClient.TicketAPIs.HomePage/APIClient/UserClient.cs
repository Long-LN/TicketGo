using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace APIClient.TicketAPIs.HomePage.APIClient
{
    public class UserClient : IUserClient, IApiClient, IHttpClientConfigurable
    {
        private readonly string keyConfigURL = "APIClient:TicketHomePage";
        private readonly HttpClient httpClient;

        public UserClient(HttpClient httpClient)
        {
            this.httpClient = httpClient;
        }

        public void Configure(HttpClient client, IConfiguration configuration)
        {
            var url = configuration.GetSection(keyConfigURL).Value;
            if (string.IsNullOrEmpty(url))
            {
                throw new InvalidOperationException($"{keyConfigURL}: URL is not configured.");
            }
            client.BaseAddress = new Uri(url);
        }

        public async Task<DataResponsive<ClientResponse.CircusAPIs.UserAuthenticate>> Authenticate(ClientRequest.CircusAPIs.UserAuthenticate requestData)
        {
            var endpoint = "v1.0/Authenticate";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.UserAuthenticate>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> ChangePassword(ClientRequest.CircusAPIs.UserChangePassword requestData)
        {
            var endpoint = "v1.0/ChangePassword";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> CheckExists(ClientRequest.CircusAPIs.UserCheckExists requestData)
        {
            var endpoint = "v1.0/CheckExists";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive<ClientResponse.CircusAPIs.UserForgotPassword>> ForgotPassword(ClientRequest.CircusAPIs.UserForgotPassword requestData)
        {
            var endpoint = "v1.0/ForgotPassword";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.UserForgotPassword>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<ClientResponse.CircusAPIs.UserGetAccountInfo> GetAccountInfo(ClientRequest.CircusAPIs.UserGetAccountInfo requestData)
        {
            var endpoint = "v1.0/GetAccountInfo";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.UserGetAccountInfo>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }

        public async Task<DataResponsive> LogLogin(ClientRequest.CircusAPIs.UserLogLogin requestData)
        {
            var endpoint = "v1.0/LogLogin";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive<ClientResponse.CircusAPIs.UserSecureBase>> Register(ClientRequest.CircusAPIs.UserRegister requestData)
        {
            var requestLog = requestData.ObjectToString().StringToObject<ClientRequest.CircusAPIs.UserRegister>();
            requestLog.PasswordHash = "****";
            var endpoint = "v1.0/Register";
            NLogLogger.Info($"requestData : {requestLog.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.UserSecureBase>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> ResetPassword(ClientRequest.CircusAPIs.UserResetPassword requestData)
        {
            var endpoint = "v1.0/ResetPassword";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> UpdateProfile(ClientRequest.CircusAPIs.UserUpdateProfile requestData)
        {
            var endpoint = "v1.0/UpdateProfile";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive<ClientResponse.CircusAPIs.UserAuthenticate>> RefeshToken(ClientRequest.CircusAPIs.CheckTokenValid requestData)
        {
            var endpoint = "v1.0/RefeshToken";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<ClientResponse.CircusAPIs.UserAuthenticate>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> VerifyEmail(ClientRequest.CircusAPIs.UserVerifyEmail requestData)
        {
            var endpoint = "v1.0/VerifyEmail";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> ResendVerifyEmail(ClientRequest.CircusAPIs.UserResendVerifyEmail requestData)
        {
            var endpoint = "v1.0/ResendVerifyEmail";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> ResendOTP(ClientRequest.CircusAPIs.UserResendOTP requestData)
        {
            var endpoint = "v1.0/ResendOTP";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }
    }
}
