using APIClient.Ticket.Admin.IAPIClient;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Microsoft.Extensions.Configuration;
using static APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin;
using Request = APIClient.Ticket.Admin.Models.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin;

namespace APIClient.Ticket.Admin.APIClient
{
    public class ShowClient : IShowClient, IApiClient, IHttpClientConfigurable
    {
        private readonly string keyConfigURL = "APIClient:TicketAPIsAdmin";
        private readonly HttpClient httpClient;

        public ShowClient(HttpClient httpClient, IConfiguration configuration)
        {
            this.httpClient = httpClient;
            var url = configuration.GetSection(keyConfigURL).Value;
            if (string.IsNullOrEmpty(url))
            {
                throw new InvalidOperationException($"{keyConfigURL}: URL is not configured.");
            }
            this.httpClient.BaseAddress = new Uri(url);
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

        public async Task<DataResponsive<Response.ShowGetList>> GetListShowResult(Request.ShowGetList requestData)
        {
            var response = await httpClient.PostAsync<DataResponsive<Response.ShowGetList>>(requestData, "v1.0/GetListShow");
            if (response == null || (response.ResponseCode > 0 && response.Data?.Shows == null))
            {
                return new DataResponsive<Response.ShowGetList>().returnData(EResponseCode.EXCEPTION, "Không tải được danh sách show");
            }
            return response;
        }

        public async Task<DataResponsive<Response.ShowGetDetail>> GetDetailShowResult(Request.ShowGetDetail requestData)
        {
            var response = await httpClient.PostAsync<DataResponsive<Response.ShowGetDetail>>(requestData, "v1.0/GetDetailShow");
            if (response == null || (response.ResponseCode > 0 && response.Data?.ShowInfo == null))
            {
                return new DataResponsive<Response.ShowGetDetail>().returnData(EResponseCode.EXCEPTION, "Không tải được thông tin show");
            }
            return response;
        }

        public async Task<DataResponsive<List<Response.CategoryDto>>> GetCategoryListResult()
        {
            var response = await httpClient.PostAsync<DataResponsive<List<Response.CategoryDto>>>(new { }, "v1.0/GetListCategory");
            if (response == null || (response.ResponseCode > 0 && response.Data == null))
            {
                return new DataResponsive<List<Response.CategoryDto>>().returnData(EResponseCode.EXCEPTION, "Không tải được thể loại show.");
            }
            return response;
        }

        public async Task<Response.ShowGetList> GetListShow(Request.ShowGetList requestData)
        {
            var endpoint = "v1.0/GetListShow";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.ShowGetList>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData?.Data ?? new();
        }

        public async Task<List<ShowGenaralInfo>> GetListShowActive()
        {
            var requestData = new Request.ShowGetList()
            {
                PageIndex = 1,
                PageSize = int.MaxValue,
                Keyword = string.Empty,
                Status = "READY"
            };
            var endpoint = "v1.0/GetListShow";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.ShowGetList>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            var data = responseData.Data;
            var list = data?.Shows ?? new();
            return list;
        }

        public async Task<List<ShowGenaralInfo>> GetListShowAvailable()
        {
            var result = await GetListShow(new Request.ShowGetList
            {
                PageIndex = 1,
                PageSize = int.MaxValue,
                Keyword = string.Empty,
                Status = "READY"
            });
            return result.Shows ?? new List<ShowGenaralInfo>();
        }

        public async Task<DataResponsive<Response.ShowInsert>> InsertShow(Request.ShowInsert requestData)
        {
            var endpoint = "v1.0/InsertShow";
            NLogLogger.Info($"requestData : Operation=InsertShow RequestType={requestData?.GetType().Name}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.ShowInsert>>(requestData, endpoint);
            NLogLogger.Info($"responseData : Operation=InsertShow ResponseCode={responseData?.ResponseCode} ShowId={responseData?.Data?.NewShowID}");
            return responseData ?? new DataResponsive<Response.ShowInsert>().returnData(EResponseCode.EXCEPTION);
        }

        public async Task<DataResponsive> UpdateShow(Request.ShowUpdate requestData)
        {
            var endpoint = "v1.0/UpdateShow";
            NLogLogger.Info($"requestData : Operation=UpdateShow ShowId={requestData?.ShowID}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : Operation=UpdateShow ShowId={requestData?.ShowID} ResponseCode={responseData?.ResponseCode}");
            return responseData ?? new DataResponsive().returnData(EResponseCode.EXCEPTION);
        }

        public async Task<DataResponsive> DeleteShow(Request.ShowDelete requestData)
        {
            var endpoint = "v1.0/DeleteShow";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData ?? new DataResponsive().returnData(EResponseCode.EXCEPTION);
        }

        public async Task<Response.ShowGetDetail> GetDetailShow(Request.ShowGetDetail requestData)
        {
            var endpoint = "v1.0/GetDetailShow";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.ShowGetDetail>>(requestData, endpoint);
            NLogLogger.Info($"responseData : Operation=GetDetailShow ResponseCode={responseData?.ResponseCode}");
            return responseData.Data;
        }

        public async Task<DataResponsive> ChangeStatus(Request.ShowChangeStatus requestData)
        {
            var endpoint = "v1.0/ChangeStatus";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData ?? new DataResponsive().returnData(EResponseCode.EXCEPTION);
        }

        public async Task<Response.ShowGetCategories> GetShowCategories(Request.ShowGetCategories requestData)
        {
            var endpoint = "v1.0/GetShowCategories";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.ShowGetCategories>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }

        public async Task<DataResponsive> AssignCategories(Request.ShowCategoryAction requestData)
        {
            var endpoint = "v1.0/AssignCategories";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> RemoveCategories(Request.ShowCategoryAction requestData)
        {
            var endpoint = "v1.0/RemoveCategories";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> ReplaceCategories(Request.ShowCategoryAction requestData)
        {
            var endpoint = "v1.0/ReplaceCategories";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }
    }
}
