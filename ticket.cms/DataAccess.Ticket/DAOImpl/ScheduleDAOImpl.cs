using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using Lib.Utils.Attributes;
using Lib.Utils.Models;
using System;
using System.Collections.Generic;
using MySqlConnector;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace DataAccess.Ticket.DAOImpl
{

    public class ScheduleDAOImpl : IScheduleDAO
    {
        private readonly IMySQLHelper dbHelper;

        public ScheduleDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            this.dbHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        }
        [LogParameter(WriteLogFull = true)]
        public ScheduleActionResponse CancelSchedule(CancelScheduleRequest requestData)
        {
            var response = new ScheduleActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleId", requestData.ScheduleId)
                .AddInput("p_CancelReason", requestData.CancelReason)
                .AddInput("p_ModifiedBy", requestData.ModifiedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Schedule_Cancel", pars);
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }
        [LogParameter(WriteLogFull = true)]
        public ScheduleActionResponse ChangeStatus(ChangeScheduleStatusRequest requestData)
        {
            var response = new ScheduleActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleID", requestData.ScheduleID)
                .AddInput("p_Status", requestData.Status)
                .AddInput("p_CancelReason", requestData.CancelReason)
                .AddInput("p_ModifiedBy", requestData.ModifiedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Schedule_ChangeStatus", pars);
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }
        [LogParameter(WriteLogFull = true)]
        public ScheduleActionResponse DeleteSchedule(DeleteScheduleRequest requestData)
        {
            var response = new ScheduleActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleId", requestData.ScheduleId)
                .AddInput("p_ModifiedBy", requestData.ModifiedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Schedule_Delete", pars);
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }
        [LogParameter(WriteLogFull = true)]
        public GetScheduleByIdResponse GetScheduleById(GetScheduleByIdRequest requestData)
        {
            var response = new GetScheduleByIdResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleId", requestData.ScheduleId)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            // Deployed order: schedule, prices, rules, action logs, locked seats.
            var result = dbHelper.GetMultipleListsSP("CMS_SP_Schedule_GetById", pars,
                typeof(ScheduleDto), typeof(SeatPriceDto), typeof(DynamicRuleDto), typeof(ActionLogDto), typeof(ScheduleLockedSeatDto));
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            if (response.ResponseCode <= 0)
            {
                return response;
            }
            response.ScheduleInfo = ((List<ScheduleDto>)result[0])?.FirstOrDefault() ?? new();
            response.SeatPrices = ((List<SeatPriceDto>)result[1]) ?? new();
            response.DynamicRules = ((List<DynamicRuleDto>)result[2]) ?? new();
            response.ActionLogs = ((List<ActionLogDto>)result[3]) ?? new();
            response.LockedSeats = ((List<ScheduleLockedSeatDto>)result[4]) ?? new();
            return response;
        }

        public GetScheduleCalendarResponse GetScheduleCalendar(GetScheduleCalendarRequest requestData)
        {
            var response = new GetScheduleCalendarResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Year", requestData.Year)
                .AddInput("p_Month", requestData.Month)
                .AddInput("p_ShowID", requestData.ShowID)
                .AddInput("p_HallId", requestData.HallId.HasValue ? (object)requestData.HallId.Value : DBNull.Value)
                .AddInput("p_Status", requestData.Status)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            // SP trả 2 Result Sets.
            var results = dbHelper.GetMultipleListsSP("CMS_SP_Schedule_GetCalendar", pars, typeof(ScheduleCalendarDailyDto), typeof(ScheduleCalendarFlatDto));
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            if (response.ResponseCode <= 0)
            {
                return response;
            }
            response.DailySummary = (List<ScheduleCalendarDailyDto>)results[0];
            response.FlatList = (List<ScheduleCalendarFlatDto>)results[1];
            return response;
        }

        public GetScheduleListResponse GetScheduleList(GetScheduleListRequest requestData)
        {
            var response = new GetScheduleListResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", requestData.ShowID.HasValue ? (object)requestData.ShowID.Value : DBNull.Value)
                .AddInput("p_HallId", requestData.HallId.HasValue ? (object)requestData.HallId.Value : DBNull.Value)
                .AddInput("p_Keyword", string.IsNullOrEmpty(requestData.Keyword) ? DBNull.Value : (object)requestData.Keyword)
                .AddInput("p_Status", string.IsNullOrEmpty(requestData.Status) ? DBNull.Value : (object)requestData.Status)
                .AddInput("p_FromDate", requestData.FromDate.HasValue ? (object)requestData.FromDate.Value : DBNull.Value)
                .AddInput("p_ToDate", requestData.ToDate.HasValue ? (object)requestData.ToDate.Value : DBNull.Value)
                .AddInput("p_PageIndex", requestData.PageIndex)
                .AddInput("p_PageSize", requestData.PageSize)
                .AddInput("p_ReturnResultSet", true)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();


            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                var resultSets = dbHelper.GetMultipleListsSP("CMS_SP_Schedule_GetList", pars, typeof(ScheduleDto), typeof(ScheduleSalesSummaryDto));
                response.Schedules = resultSets.Count > 0 ? resultSets[0].Cast<ScheduleDto>().ToList() : new();
                response.SalesSummary = resultSets.Count > 1 ? resultSets[1].Cast<ScheduleSalesSummaryDto>().FirstOrDefault() ?? new() : new();
            }
            else
            {
                response.Schedules = dbHelper.GetListSP<ScheduleDto>("CMS_SP_Schedule_GetList", pars);
            }
            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }

        public GetSchedulePriceHistoryResponse GetPriceHistory(GetSchedulePriceHistoryRequest requestData)
        {
            var response = new GetSchedulePriceHistoryResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleId", requestData.ScheduleId)
                .AddInput("p_LogType", requestData.LogType)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            response.Histories = dbHelper.GetListSP<PriceHistoryDto>("CMS_SP_Schedule_GetPriceHistory", pars);
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }
        [LogParameter(WriteLogFull = true)]
        public InsertScheduleResponse InsertSchedule(InsertScheduleRequest requestData)
        {
            var response = new InsertScheduleResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", requestData.ShowID)
                .AddInput("p_HallId", requestData.HallId)
                .AddInput("p_StartTime", requestData.StartTime)
                .AddInput("p_EndTime", requestData.EndTime)
                .AddInput("p_OpenSaleTime", requestData.OpenSaleTime)
                .AddInput("p_CloseSaleTime", requestData.CloseSaleTime)
                .AddInput("p_CheckInTime", requestData.CheckInTime)
                .AddInput("p_CheckInEndTime", requestData.CheckInEndTime.HasValue ? (object)requestData.CheckInEndTime.Value : DBNull.Value)
                .AddInput("p_Duration", requestData.Duration)
                .AddInput("p_ResponsibleStaff", requestData.ResponsibleStaff)
                .AddInput("p_Notes", requestData.Notes)
                .AddInput("p_CreatedBy", requestData.CreatedBy)
                .AddOutput("p_NewScheduleId", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            pars.Single(p => p.ParameterName == "p_CheckInEndTime").MySqlDbType = MySqlDbType.DateTime;
            pars.Single(p => p.ParameterName == "p_CheckInTime").MySqlDbType = MySqlDbType.DateTime;
            dbHelper.ExecuteNonQuerySP("CMS_SP_Schedule_Insert", pars);
            response.NewScheduleId = pars.GetValue<int>("p_NewScheduleId");
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }
        [LogParameter(WriteLogFull = true)]
        public ScheduleActionResponse LockSeats(LockSeatsRequest requestData)
        {
            var response = new ScheduleActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleId", requestData.ScheduleId)
                .AddInput("p_SeatIdsJson", requestData.SeatIdsJson)
                .AddInput("p_LockReason", requestData.LockReason ?? "")
                .AddInput("p_LockedBy", requestData.LockedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Schedule_LockSeats", pars);
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }
        [LogParameter(WriteLogFull = true)]
        public ScheduleActionResponse SetPrice(SetSchedulePriceRequest requestData)
        {
            var response = new ScheduleActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleId", requestData.ScheduleId)
                .AddInput("p_PriceJson", requestData.PriceJson)
                .AddInput("p_DynamicRuleIdsJson", requestData.DynamicRuleIdsJson)
                .AddInput("p_ModifiedBy", requestData.ModifiedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Schedule_SetPrice", pars);
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }
        [LogParameter(WriteLogFull = true)]
        public ScheduleActionResponse UnlockSeats(UnlockSeatsRequest requestData)
        {
            var response = new ScheduleActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleId", requestData.ScheduleId)
                .AddInput("p_SeatIdsJson", requestData.SeatIdsJson)
                .AddInput("p_UnlockedBy", requestData.UnlockedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Schedule_UnlockSeats", pars);
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }
        [LogParameter(WriteLogFull = true)]
        public ScheduleActionResponse UpdateSchedule(UpdateScheduleRequest requestData)
        {
            var response = new ScheduleActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleId", requestData.ScheduleId)
                .AddInput("p_HallId", requestData.HallId)
                .AddInput("p_StartTime", requestData.StartTime)
                .AddInput("p_EndTime", requestData.EndTime)
                .AddInput("p_OpenSaleTime", requestData.OpenSaleTime)
                .AddInput("p_CloseSaleTime", requestData.CloseSaleTime)
                .AddInput("p_CheckInTime", requestData.CheckInTime)
                .AddInput("p_CheckInEndTime", requestData.CheckInEndTime.HasValue ? (object)requestData.CheckInEndTime.Value : DBNull.Value)
                .AddInput("p_Duration", requestData.Duration)
                .AddInput("p_ResponsibleStaff", requestData.ResponsibleStaff)
                .AddInput("p_Notes", requestData.Notes)
                .AddInput("p_ModifiedBy", requestData.ModifiedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                .Build();

            pars.Single(p => p.ParameterName == "p_CheckInEndTime").MySqlDbType = MySqlDbType.DateTime;
            pars.Single(p => p.ParameterName == "p_CheckInTime").MySqlDbType = MySqlDbType.DateTime;
            dbHelper.ExecuteNonQuerySP("CMS_SP_Schedule_Update", pars);
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }
        [LogParameter(WriteLogFull = true)]
        public ScheduleActionResponse UpdateScheduleStatus(UpdateScheduleStatusRequest requestData)
        {
            var response = new ScheduleActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleId", requestData.ScheduleId)
                .AddInput("p_Status", requestData.Status)
                .AddInput("p_CancelReason", requestData.CancelReason)
                .AddInput("p_ModifiedBy", requestData.ModifiedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            dbHelper.ExecuteNonQuerySP("CMS_SP_Schedule_ChangeStatus", pars);
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }

        public GetSeatMapJsonResponse GetSeatMapJson(GetSeatMapJsonRequest requestData)
        {
            var response = new GetSeatMapJsonResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleId", requestData.ScheduleId)
                .AddOutput("p_BackgroundImageUrl", MySqlDbType.VarChar, 2048)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var rows = dbHelper.GetListSP<ScheduleSeatMapJsonDto>("CMS_SP_Schedule_GetSeatMap_JSON", pars);
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            if (response.ResponseCode > 0)
            {
                response.BackgroundImageUrl = pars.GetValue<string>("p_BackgroundImageUrl");
                var json = rows.FirstOrDefault()?.SeatMapJson;
                if (string.IsNullOrWhiteSpace(json))
                {
                    throw new InvalidOperationException("Schedule seat map result is missing");
                }
                response.Seats = Newtonsoft.Json.JsonConvert.DeserializeObject<List<SeatMapDto>>(json)
                    ?? throw new InvalidOperationException("Schedule seat map result is null");
            }
            return response;
        }
        [LogParameter(WriteLogFull = true)]
        public ScheduleActionResponse AutoUpdateStatus()
        {
            var response = new ScheduleActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .Build();
            dbHelper.ExecuteNonQuerySP("CMS_SP_Schedule_AutoUpdateStatus", pars);
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            return response;
        }

        public GetItemsForSaleByScheduleResponse GetItemsForSaleBySchedule(GetItemsForSaleByScheduleRequest requestData)
        {
            var response = new GetItemsForSaleByScheduleResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleId", requestData.ScheduleId)
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                .Build();

            response.Items = dbHelper.GetListSP<ItemForSaleDto>("SP_GetItemsForSaleBySchedule", pars);
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }
        [LogParameter(WriteLogFull = true)]
        public AutoRefundByScheduleResponse AutoRefundBySchedule(AutoRefundByScheduleRequest requestData)
        {
            var response = new AutoRefundByScheduleResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ScheduleId", requestData.ScheduleId)
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                .Build();

            var result = dbHelper.GetMultipleListsSP("SP_Order_AutoRefundBySchedule", pars, typeof(OrderRefundModel), typeof(OrderRefundModel));
            response.B2CRefundList = (List<OrderRefundModel>)result[0];
            response.B2BRefundList = (List<OrderRefundModel>)result[1];
            response.ResponseCode = pars.GetValue<long>("p_ResponseCode");
            response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return response;
        }
    }
}
