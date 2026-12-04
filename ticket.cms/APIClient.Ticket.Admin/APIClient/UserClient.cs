using APIClient.Ticket.Admin.IAPIClient;
using Lib.Utils;
using Lib.Utils.Extentions;
using Microsoft.Extensions.Configuration;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace APIClient.Ticket.Admin.APIClient
{
    public class UserClient : IUserClient, IApiClient, IHttpClientConfigurable
    {
        private const string KeyConfigUrl = "APIClient:TicketAPIsAdmin";

        private readonly HttpClient httpClient;

        public UserClient(HttpClient httpClient)
        {
            this.httpClient = httpClient;
        }

        public void Configure(HttpClient client, IConfiguration configuration)
        {
            var url = configuration.GetSection(KeyConfigUrl).Value;
            if (string.IsNullOrEmpty(url))
            {
                throw new InvalidOperationException($"{KeyConfigUrl}: URL is not configured.");
            }

            client.BaseAddress = new Uri(url);
        }

        public async Task<Response.UserGetList> GetListUser(Request.UserGetList requestData)
        {
            const string endpoint = "v1.0/GetListUser";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive<Response.UserGetList>>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData?.Data;
        }

        public async Task<Response.UserGetById> GetUserById(Request.UserGetById requestData)
        {
            const string endpoint = "v1.0/GetUserById";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive<Response.UserGetById>>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData?.Data;
        }

        public async Task<DataResponsive<Response.UserInsert>> InsertUser(Request.UserInsert requestData)
        {
            const string endpoint = "v1.0/InsertUser";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info(
                    $"requestData : UserInsert {{ Email = {requestData.Email}, Fullname = {requestData.Fullname}, Phone = {requestData.Phone}, DoB = {(requestData.DoB.HasValue ? requestData.DoB.Value.ToString("O") : "null")}, Gender = {requestData.Gender}, CreatedBy = {requestData.CreatedBy} }}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive<Response.UserInsert>>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData;
        }

        public async Task<DataResponsive> UpdateUser(Request.UserUpdate requestData)
        {
            const string endpoint = "v1.0/UpdateUser";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"requestData : UserUpdate {{ UserId = {requestData.UserId} }}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData;
        }

        public async Task<DataResponsive> ChangeUserStatus(Request.UserChangeStatus requestData)
        {
            const string endpoint = "v1.0/ChangeUserStatus";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData;
        }

        public async Task<DataResponsive> DeleteUser(Request.UserDelete requestData)
        {
            const string endpoint = "v1.0/DeleteUser";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData;
        }

        public async Task<DataResponsive> ResetUserPassword(Request.UserResetPassword requestData)
        {
            const string endpoint = "v1.0/ResetUserPassword";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"requestData : UserResetPassword {{ UserId = {requestData.UserId} }}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData;
        }

        public async Task<Response.UserGetOrderHistory> GetUserOrderHistory(Request.UserGetOrderHistory requestData)
        {
            const string endpoint = "v1.0/GetUserOrderHistory";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive<Response.UserGetOrderHistory>>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData?.Data;
        }

        public async Task<DataResponsive> BatchUpdateUserLimit(Request.UserBatchUpdateLimit requestData)
        {
            const string endpoint = "v1.0/BatchUpdateUserLimit";
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"requestData : UserBatchUpdateLimit {{ UserCount = {requestData.UserIds.Count} }}");
            }
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            }
            return responseData;
        }
    }
}
