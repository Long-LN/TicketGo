using APIClient.Ticket.Admin.IAPIClient;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Microsoft.Extensions.Configuration;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using Request = APIClient.Ticket.Admin.Models.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin;

namespace APIClient.Ticket.Admin.APIClient
{
    public class ReportClient : IReportClient, IApiClient, IHttpClientConfigurable
    {
        private readonly string keyConfigURL = "APIClient:TicketAPIsAdmin";
        private readonly HttpClient httpClient;

        public ReportClient(HttpClient httpClient, IConfiguration configuration)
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

        public async Task<DataResponsive<Response.ReportSalesSummary_ResponseData>> GetSalesSummary(Request.ReportSalesSummary requestData)
        {
            var endpoint = "v1.0/GetSalesSummary";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.ReportSalesSummary_ResponseData>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData?.ObjectToString()}");
            if (responseData == null)
            {
                return new DataResponsive<Response.ReportSalesSummary_ResponseData>().returnData(EResponseCode.EXCEPTION, "Không lấy được dữ liệu báo cáo");
            }
            return responseData;
        }

        public async Task<DataResponsive<Response.ReportSalesDetail_ResponseData>> GetSalesDetail(Request.ReportSalesDetail requestData)
        {
            var endpoint = "v1.0/GetSalesDetail";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.ReportSalesDetail_ResponseData>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData?.ObjectToString()}");
            if (responseData == null)
            {
                return new DataResponsive<Response.ReportSalesDetail_ResponseData>().returnData(EResponseCode.EXCEPTION, "Không lấy được dữ liệu báo cáo");
            }
            return responseData;
        }

        public async Task<DataResponsive<Response.ReportCancelDetail_ResponseData>> GetCancelDetail(Request.ReportCancelDetail requestData)
        {
            var endpoint = "v1.0/GetCancelDetail";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.ReportCancelDetail_ResponseData>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData?.ObjectToString()}");
            if (responseData == null)
            {
                return new DataResponsive<Response.ReportCancelDetail_ResponseData>().returnData(EResponseCode.EXCEPTION, "Không lấy được dữ liệu báo cáo");
            }
            return responseData;
        }
    }
}
