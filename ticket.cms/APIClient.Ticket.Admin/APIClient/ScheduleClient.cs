using APIClient.Ticket.Admin.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Text;

namespace APIClient.Ticket.Admin.APIClient
{
    public class ScheduleClient : IScheduleClient, IApiClient, IHttpClientConfigurable
    {
        private readonly string keyConfigURL = "APIClient:TicketAPIsAdmin";
        private readonly HttpClient httpClient;

        public ScheduleClient(HttpClient httpClient)
        {
            this.httpClient = httpClient;
        }

        public void Configure(HttpClient client, IConfiguration configuration)
        {
            var url = configuration.GetSection(keyConfigURL).Value;
            if (string.IsNullOrEmpty(url)) throw new InvalidOperationException($"{keyConfigURL}: URL is not configured.");
            client.BaseAddress = new Uri(url);
        }

        public async Task<DataResponsive> CancelSchedule(ClientRequest.TicketAPIsAdmin.ScheduleCancel requestData)
        {
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var response = await httpClient.PostAsync<DataResponsive>(requestData, "v1.0/CancelSchedule");
            NLogLogger.Info($"responseData : {response.ObjectToString()}");
            return response;
        }

        public async Task<DataResponsive> ChangeStatus(ClientRequest.TicketAPIsAdmin.ScheduleChangeStatus requestData)
        {
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var response = await httpClient.PostAsync<DataResponsive>(requestData, "v1.0/ChangeScheduleStatus");
            NLogLogger.Info($"responseData : {response.ObjectToString()}");
            return response;
        }

        public async Task<DataResponsive> DeleteSchedule(ClientRequest.TicketAPIsAdmin.ScheduleDelete requestData)
        {
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var response = await httpClient.PostAsync<DataResponsive>(requestData, "v1.0/DeleteSchedule");
            NLogLogger.Info($"responseData : {response.ObjectToString()}");
            return response;
        }

        public async Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetById>> GetScheduleById(ClientRequest.TicketAPIsAdmin.ScheduleGetById requestData)
        {
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var response = await httpClient.PostAsync<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetById>>(requestData, "v1.0/GetScheduleById");
            NLogLogger.Info($"responseData : {response.ObjectToString()}");
            if (response == null || (response.ResponseCode > 0 && response.Data?.ScheduleInfo?.ScheduleId != requestData.ScheduleId))
            {
                return new DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetById>().returnData(EResponseCode.EXCEPTION, "Không tải được lịch diễn");
            }
            return response;
        }

        public async Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetCalendar>> GetScheduleCalendar(ClientRequest.TicketAPIsAdmin.ScheduleGetCalendar requestData)
        {
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var response = await httpClient.PostAsync<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetCalendar>>(requestData, "v1.0/GetScheduleCalendar");
            NLogLogger.Info($"responseData : {response.ObjectToString()}");
            if (response == null || (response.ResponseCode > 0 && response.Data == null))
            {
                return new DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetCalendar>().returnData(EResponseCode.EXCEPTION, "Không tải được lịch tháng");
            }
            return response;
        }

        public async Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetList>> GetScheduleList(ClientRequest.TicketAPIsAdmin.ScheduleGetList requestData)
        {
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var response = await httpClient.PostAsync<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetList>>(requestData, "v1.0/GetScheduleList");
            NLogLogger.Info($"responseData : {response.ObjectToString()}");
            if (response == null || (response.ResponseCode > 0 && response.Data == null))
            {
                return new DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetList>().returnData(EResponseCode.EXCEPTION, "Không tải được danh sách lịch diễn");
            }
            return response;
        }

        public async Task<ClientResponse.TicketAPIsAdmin.ScheduleGetPriceHistory> GetPriceHistory(ClientRequest.TicketAPIsAdmin.ScheduleGetPriceHistory requestData)
        {
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var response = await httpClient.PostAsync<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetPriceHistory>>(requestData, "v1.0/GetPriceHistory");
            NLogLogger.Info($"responseData : {response.ObjectToString()}");
            return response.Data;
        }

        public async Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleInsert>> InsertSchedule(ClientRequest.TicketAPIsAdmin.ScheduleInsert requestData)
        {
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var response = await httpClient.PostAsync<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleInsert>>(requestData, "v1.0/InsertSchedule");
            NLogLogger.Info($"responseData : {response.ObjectToString()}");
            return response;
        }

        public async Task<DataResponsive> LockSeats(ClientRequest.TicketAPIsAdmin.ScheduleLockSeats requestData)
        {
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var response = await httpClient.PostAsync<DataResponsive>(requestData, "v1.0/LockSeats");
            NLogLogger.Info($"responseData : {response.ObjectToString()}");
            return response;
        }

        public async Task<DataResponsive> SetPrice(ClientRequest.TicketAPIsAdmin.ScheduleSetPrice requestData)
        {
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var response = await httpClient.PostAsync<DataResponsive>(requestData, "v1.0/SetPrice");
            NLogLogger.Info($"responseData : {response.ObjectToString()}");
            return response;
        }

        public async Task<DataResponsive> UpdateSchedule(ClientRequest.TicketAPIsAdmin.ScheduleUpdate requestData)
        {
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var response = await httpClient.PostAsync<DataResponsive>(requestData, "v1.0/UpdateSchedule");
            NLogLogger.Info($"responseData : {response.ObjectToString()}");
            return response;
        }

        public async Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetSeatMapJson>> GetSeatMapJson(ClientRequest.TicketAPIsAdmin.ScheduleGetSeatMapJson requestData)
        {
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var response = await httpClient.PostAsync<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetSeatMapJson>>(requestData, "v1.0/GetSeatMapJson");
            //NLogLogger.Info($"responseData : {response.ObjectToString()}");
            return response;
        }

        public async Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetItemsForSale>> GetItemsForSaleBySchedule(ClientRequest.TicketAPIsAdmin.ScheduleGetItemsForSale requestData)
        {
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var response = await httpClient.PostAsync<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetItemsForSale>>(requestData, "v1.0/GetItemsForSaleBySchedule");
            NLogLogger.Info($"responseData : {response.ObjectToString()}");
            return response;
        }
    }
}
