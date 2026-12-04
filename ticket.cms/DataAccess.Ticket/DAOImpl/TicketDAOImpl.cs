using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using MySqlConnector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;

namespace DataAccess.Ticket.DAOImpl
{
    public class TicketDAOImpl : ITicketDAO
    {
        private readonly IMySQLHelper dbHelper;

        public TicketDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            dbHelper = dBHelperFactory.GetOrAddDBHelper(
                "Ticket",
                ConnectionString.ResolveLocal("Ticket"));
        }

        public GetTicketShowDropdownRawResponse GetTicketShowDropdown(GetTicketShowDropdownRequest requestData)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Keyword", DbValue(NormalizeText(requestData?.Keyword)))
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                .Build();

            var rows = dbHelper.GetListSP<TicketShowDropdownRawItem>("SP_Show_GetListForDropdown", pars) ?? new List<TicketShowDropdownRawItem>();

            return new GetTicketShowDropdownRawResponse
            {
                Shows = rows,
                ResponseCode = GetOutputInt(pars, "p_ResponseCode"),
                ResponseMessage = GetOutputString(pars, "p_ResponseMessage")
            };
        }

        public GetTicketScheduleDropdownRawResponse GetTicketScheduleDropdown(GetTicketScheduleDropdownRequest requestData)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", DbValue(requestData?.ShowId))
                .AddInput("p_FromDate", DbValue(requestData?.FromDate))
                .AddInput("p_ToDate", DbValue(requestData?.ToDate))
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                .Build();

            var rows = dbHelper.GetListSP<TicketScheduleDropdownRawItem>("SP_ShowSchedule_GetListForDropdown", pars) ?? new List<TicketScheduleDropdownRawItem>();

            return new GetTicketScheduleDropdownRawResponse
            {
                Schedules = rows,
                ResponseCode = GetOutputInt(pars, "p_ResponseCode"),
                ResponseMessage = GetOutputString(pars, "p_ResponseMessage")
            };
        }

        public GetTicketListRawResponse GetTicketList(GetTicketListRequest requestData)
        {
            var rows = GetTicketListRows(
                requestData,
                out var totalRecords,
                out var responseCode,
                out var responseMessage);

            return new GetTicketListRawResponse
            {
                Tickets = rows,
                TotalRecords = rows.FirstOrDefault()?.TotalRecords?? totalRecords,
                ResponseCode = responseCode,
                ResponseMessage = responseMessage
            };
        }

        public GetTicketDetailRawResponse GetTicketDetail(GetTicketDetailRequest requestData)
        {
            NLogLogger.Info($"GetTicketDetail SP request: {requestData}");
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_OrderID", requestData.OrderId)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var resultSets = dbHelper.GetMultipleListsSP(
                "CMS_SP_Ticket_GetById",
                pars,
                typeof(TicketDetailRawData),
                typeof(TicketSeatHistoryRawItem)) ?? new List<IList>();

            var detailRows = resultSets.Count > 0
                ? resultSets[0].Cast<TicketDetailRawData>().ToList()
                : new List<TicketDetailRawData>();
            var seatHistoryRows = resultSets.Count > 1
                ? resultSets[1].Cast<TicketSeatHistoryRawItem>().ToList()
                : new List<TicketSeatHistoryRawItem>();

            var detailRowForLog = detailRows.FirstOrDefault();
            NLogLogger.Info(
                $"GetTicketDetail SP response: responseCode = {pars.GetValue<int>("p_ResponseCode")}, " +
                $"orderId = {detailRowForLog?.OrderID ?? requestData.OrderId}, paymentCode = {detailRowForLog?.PaymentCode?.Trim()}, " +
                $"affiliateCodePresent = {!string.IsNullOrWhiteSpace(detailRowForLog?.AffiliateCode)}, " +
                $"detailRows = {detailRows.Count}, seatHistoryRows = {seatHistoryRows.Count}.");
            return new GetTicketDetailRawResponse
            {
                TicketInfo = detailRows.FirstOrDefault(),
                SeatHistories = seatHistoryRows,
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty
            };
        }

        public BaseActionResponse RevokeTicket(RevokeTicketRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_TicketID", requestData.TicketId)
                .AddInput("p_Reason", DbValue(NormalizeText(requestData?.Reason)))
                .AddInput("p_ActionType", DbValue(NormalizeText(requestData?.ActionType)))
                .AddInput("p_CreatedBy", DbValue(NormalizeText(requestData?.CreatedBy)))
                .AddInput("p_Source", DbValue(NormalizeText(requestData?.Source)))
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Ticket_Revoke", pars);

            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public BaseActionResponse RefundFailedTicket(RefundFailedTicketRequest requestData)
        {
            var response = new BaseActionResponse();
            var actionBy = NormalizeText(requestData?.ActionBy) ?? "apis-admin";
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_OrderID", requestData.OrderId)
                .AddInput("p_Reason", DbValue(NormalizeText(requestData?.Reason)))
                .AddInput("p_ActionBy", actionBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Ticket_RefundFailed", pars);

            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        public BaseActionResponse CancelOrder(CancelOrderRequest requestData)
        {
            var response = new BaseActionResponse();
            var cancelledBy = NormalizeText(requestData?.CancelledBy) ?? "apis-admin";
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_OrderID", requestData.OrderId)
                .AddInput("p_Reason", DbValue(NormalizeText(requestData?.Reason)))
                .AddInput("p_CancelledBy", cancelledBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Order_Cancel", pars);

            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return response;
        }

        private List<TicketListRawItem> GetTicketListRows(
            GetTicketListRequest requestData,
            out int totalRecords,
            out int responseCode,
            out string responseMessage)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Keyword", DbValue(NormalizeText(requestData?.Keyword)))
                .AddInput("p_ShowID", DbValue(requestData?.ShowId))
                .AddInput("p_ScheduleId", DbValue(requestData?.ScheduleId))
                .AddInput("p_CustomerType", DbValue(NormalizeText(requestData?.CustomerType)))
                .AddInput("p_OrderStatus", DbValue(NormalizeText(requestData?.OrderStatus)))
                .AddInput("p_TransactionStatus", DbValue(NormalizeText(requestData?.TransactionStatus)))
                .AddInput("p_FromDate", DbValue(requestData?.FromDate))
                .AddInput("p_ToDate", DbValue(requestData?.ToDate))
                .AddInput("p_PageIndex", requestData?.PageIndex > 0 ? requestData.PageIndex : 1)
                .AddInput("p_PageSize", requestData?.PageSize > 0 ? requestData.PageSize : 20)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .Build();

            var rows = dbHelper.GetListSP<TicketListRawItem>("CMS_SP_Ticket_GetList", pars) ?? new List<TicketListRawItem>();

            totalRecords = pars.GetValue<int>("p_TotalRecords");
            responseCode = pars.GetValue<int>("p_ResponseCode");
            responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            return rows;
        }

        private static string NormalizeText(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static object DbValue(object value)
        {
            return value ?? DBNull.Value;
        }

        private static int GetOutputInt(IEnumerable<MySqlParameter> pars, string parameterName)
        {
            var value = pars.FirstOrDefault(x => string.Equals(x.ParameterName, parameterName, StringComparison.OrdinalIgnoreCase))?.Value;
            return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
        }

        private static string GetOutputString(IEnumerable<MySqlParameter> pars, string parameterName)
        {
            var value = pars.FirstOrDefault(x => string.Equals(x.ParameterName, parameterName, StringComparison.OrdinalIgnoreCase))?.Value;
            return value == null || value == DBNull.Value ? string.Empty : Convert.ToString(value) ?? string.Empty;
        }

    }
}
