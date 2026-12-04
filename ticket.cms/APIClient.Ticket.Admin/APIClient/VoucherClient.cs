using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.Admin.Models;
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
    public class VoucherClient : IVoucherClient, IApiClient, IHttpClientConfigurable
    {
        private readonly string keyConfigURL = "APIClient:TicketAPIsAdmin";
        private readonly HttpClient httpClient;

        public VoucherClient(HttpClient httpClient, IConfiguration configuration)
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

        public async Task<DataResponsive<Response.VoucherGetListResponse>> GetList(Request.VoucherGetList requestData)
        {
            var endpoint = "v1.0/Voucher/list";
            var response = await httpClient.PostAsync<DataResponsive<Response.VoucherGetListResponse>>(requestData, endpoint);
            if (response == null)
            {
                return new DataResponsive<Response.VoucherGetListResponse>().returnData(EResponseCode.EXCEPTION, "Exception");
            }
            return response;
        }

        public async Task<DataResponsive<Response.VoucherGetByIdResponse>> GetById(long voucherId)
        {
            var endpoint = $"v1.0/Voucher/{voucherId}";
            var response = await httpClient.GetAsync<DataResponsive<Response.VoucherGetByIdResponse>>(endpoint);
            if (response == null)
            {
                return new DataResponsive<Response.VoucherGetByIdResponse>().returnData(EResponseCode.EXCEPTION, "Exception");
            }
            return response;
        }

        public async Task<DataResponsive<Response.VoucherGetUsageHistoryResponse>> GetUsageHistory(Request.VoucherGetUsageHistory requestData)
        {
            var endpoint = "v1.0/Voucher/usage-history";
            var response = await httpClient.PostAsync<DataResponsive<Response.VoucherGetUsageHistoryResponse>>(requestData, endpoint);
            if (response == null)
            {
                return new DataResponsive<Response.VoucherGetUsageHistoryResponse>().returnData(EResponseCode.EXCEPTION, "Exception");
            }
            return response;
        }

        public async Task<DataResponsive> Save(Request.VoucherSave requestData)
        {
            var endpoint = "v1.0/Voucher/save";
            var response = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            if (response == null)
            {
                return new DataResponsive().returnData(EResponseCode.EXCEPTION, "Exception");
            }
            return response;
        }

        public async Task<DataResponsive> ChangeStatus(Request.VoucherChangeStatus requestData)
        {
            var endpoint = "v1.0/Voucher/status";
            var response = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            if (response == null)
            {
                return new DataResponsive().returnData(EResponseCode.EXCEPTION, "Exception");
            }
            return response;
        }

        public async Task<DataResponsive> Delete(Request.VoucherDelete requestData)
        {
            var endpoint = "v1.0/Voucher/delete";
            var response = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            if (response == null)
            {
                return new DataResponsive().returnData(EResponseCode.EXCEPTION, "Exception");
            }
            return response;
        }

        public async Task<DataResponsive> ToggleVisible(Request.VoucherToggleVisible requestData)
        {
            var endpoint = "v1.0/Voucher/toggle-visible";
            var response = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            if (response == null)
            {
                return new DataResponsive().returnData(EResponseCode.EXCEPTION, "Exception");
            }
            return response;
        }

        public async Task<DataResponsive<Response.VoucherGetAudienceMembersResponse>> GetAudienceMembers(Request.VoucherGetAudienceMembers requestData)
        {
            var endpoint = "v1.0/Voucher/audience-members";
            var response = await httpClient.PostAsync<DataResponsive<Response.VoucherGetAudienceMembersResponse>>(requestData, endpoint);
            if (response == null)
            {
                return new DataResponsive<Response.VoucherGetAudienceMembersResponse>().returnData(EResponseCode.EXCEPTION, "Exception");
            }
            return response;
        }
    }
}
