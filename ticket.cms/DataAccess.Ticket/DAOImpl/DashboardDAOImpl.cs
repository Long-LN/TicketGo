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

namespace DataAccess.Ticket.DAOImpl
{
    public class DashboardDAOImpl : IDashboardDAO
    {
        private readonly IMySQLHelper dbHelper;

        public DashboardDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            dbHelper = dBHelperFactory.GetOrAddDBHelper(
                "Ticket",
                ConnectionString.ResolveLocal("Ticket"));
        }

        public GetDashboardOverviewRawResponse GetDashboardOverview(GetDashboardOverviewRequest requestData)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_AsOfDate", DbValue(requestData?.AsOfDate))
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                .Build();

            var resultSets = dbHelper.GetMultipleListsSP(
                "CMS_SP_Dashboard_GetOverview",
                pars,
                typeof(DashboardOverviewMonthSummaryRawItem),
                typeof(DashboardOverviewPreviousPeriodRawItem),
                typeof(DashboardOverviewTopShowRawItem),
                typeof(DashboardOverviewRecentDayRawItem),
                typeof(DashboardUpcomingScheduleRawItem)) ?? new List<IList>();

            return new GetDashboardOverviewRawResponse
            {
                MonthSummary = resultSets.Count > 0
                    ? resultSets[0].Cast<DashboardOverviewMonthSummaryRawItem>().ToList()
                    : new List<DashboardOverviewMonthSummaryRawItem>(),
                PreviousPeriodSummary = resultSets.Count > 1
                    ? resultSets[1].Cast<DashboardOverviewPreviousPeriodRawItem>().ToList()
                    : new List<DashboardOverviewPreviousPeriodRawItem>(),
                TopShows = resultSets.Count > 2
                    ? resultSets[2].Cast<DashboardOverviewTopShowRawItem>().ToList()
                    : new List<DashboardOverviewTopShowRawItem>(),
                RecentDays = resultSets.Count > 3
                    ? resultSets[3].Cast<DashboardOverviewRecentDayRawItem>().ToList()
                    : new List<DashboardOverviewRecentDayRawItem>(),
                UpcomingSchedules = resultSets.Count > 4
                    ? resultSets[4].Cast<DashboardUpcomingScheduleRawItem>().ToList()
                    : new List<DashboardUpcomingScheduleRawItem>(),
                ResponseCode = GetOutputInt(pars, "p_ResponseCode"),
                ResponseMessage = GetOutputString(pars, "p_ResponseMessage")
            };
        }

        public GetDashboardAdminRawResponse GetDashboardAdminOverview(GetDashboardAdminRequest requestData)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Month", DbValue(requestData?.Month))
                .AddInput("p_Year", DbValue(requestData?.Year))
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                .Build();

            var resultSets = dbHelper.GetMultipleListsSP(
                "CMS_SP_Admin_GetDashboard",
                pars,
                typeof(DashboardAdminOverviewSummaryRawItem),
                typeof(DashboardUpcomingScheduleRawItem),
                typeof(DashboardAdminRevenueByDayRawItem),
                typeof(DashboardAdminChannelShareRawItem)) ?? new List<IList>();

            return new GetDashboardAdminRawResponse
            {
                Summary = resultSets.Count > 0
                    ? resultSets[0].Cast<DashboardAdminOverviewSummaryRawItem>().ToList()
                    : new List<DashboardAdminOverviewSummaryRawItem>(),
                UpcomingSchedules = resultSets.Count > 1
                    ? resultSets[1].Cast<DashboardUpcomingScheduleRawItem>().ToList()
                    : new List<DashboardUpcomingScheduleRawItem>(),
                RevenueByDay = resultSets.Count > 2
                    ? resultSets[2].Cast<DashboardAdminRevenueByDayRawItem>().ToList()
                    : new List<DashboardAdminRevenueByDayRawItem>(),
                ChannelShares = resultSets.Count > 3
                    ? resultSets[3].Cast<DashboardAdminChannelShareRawItem>().ToList()
                    : new List<DashboardAdminChannelShareRawItem>(),
                TopShows = new List<DashboardOverviewTopShowRawItem>(),
                ResponseCode = GetOutputInt(pars, "p_ResponseCode"),
                ResponseMessage = GetOutputString(pars, "p_ResponseMessage")
            };
        }

        public GetDashboardSalesVelocityRawResponse GetDashboardSalesVelocity(GetDashboardSalesVelocityRequest requestData)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", DbValue(requestData?.ShowId))
                .AddInput("p_FromDate", DbValue(requestData?.FromDate))
                .AddInput("p_ToDate", DbValue(requestData?.ToDate))
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                .Build();

            var rows = dbHelper.GetListSP<DashboardSalesVelocityRawItem>("CMS_SP_Dashboard_SalesVelocity", pars)
                ?? new List<DashboardSalesVelocityRawItem>();

            return new GetDashboardSalesVelocityRawResponse
            {
                Items = rows,
                ResponseCode = GetOutputInt(pars, "p_ResponseCode"),
                ResponseMessage = GetOutputString(pars, "p_ResponseMessage")
            };
        }

        public GetDashboardOccupancyHeatmapRawResponse GetDashboardOccupancyHeatmap(GetDashboardOccupancyHeatmapRequest requestData)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", DbValue(requestData?.ShowId))
                .AddInput("p_FromDate", DbValue(requestData?.FromDate))
                .AddInput("p_ToDate", DbValue(requestData?.ToDate))
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                .Build();

            var rows = dbHelper.GetListSP<DashboardOccupancyHeatmapRawItem>("CMS_SP_Dashboard_OccupancyHeatmap", pars)
                ?? new List<DashboardOccupancyHeatmapRawItem>();

            return new GetDashboardOccupancyHeatmapRawResponse
            {
                Items = rows,
                ResponseCode = GetOutputInt(pars, "p_ResponseCode"),
                ResponseMessage = GetOutputString(pars, "p_ResponseMessage")
            };
        }

        public GetDashboardChannelDemographicsRawResponse GetDashboardChannelDemographics(GetDashboardChannelDemographicsRequest requestData)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", DbValue(requestData?.ShowId))
                .AddInput("p_FromDate", DbValue(requestData?.FromDate))
                .AddInput("p_ToDate", DbValue(requestData?.ToDate))
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                .Build();

            var rows = dbHelper.GetListSP<DashboardChannelDemographicsRawItem>("CMS_SP_Dashboard_ChannelDemographics", pars)
                ?? new List<DashboardChannelDemographicsRawItem>();

            return new GetDashboardChannelDemographicsRawResponse
            {
                Items = rows,
                ResponseCode = GetOutputInt(pars, "p_ResponseCode"),
                ResponseMessage = GetOutputString(pars, "p_ResponseMessage")
            };
        }

        public GetDashboardFinanceReconRawResponse GetDashboardFinanceRecon(GetDashboardFinanceReconRequest requestData)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_FromDate", DbValue(requestData?.FromDate))
                .AddInput("p_ToDate", DbValue(requestData?.ToDate))
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                .Build();

            var resultSets = dbHelper.GetMultipleListsSP(
                "CMS_SP_Dashboard_FinanceRecon",
                pars,
                typeof(DashboardFinanceReconSummaryRawItem),
                typeof(DashboardFinanceReconDetailRawItem)) ?? new List<IList>();

            return new GetDashboardFinanceReconRawResponse
            {
                Summary = resultSets.Count > 0
                    ? resultSets[0].Cast<DashboardFinanceReconSummaryRawItem>().FirstOrDefault()
                    : null,
                Items = resultSets.Count > 1
                    ? resultSets[1].Cast<DashboardFinanceReconDetailRawItem>().ToList()
                    : new List<DashboardFinanceReconDetailRawItem>(),
                ResponseCode = GetOutputInt(pars, "p_ResponseCode"),
                ResponseMessage = GetOutputString(pars, "p_ResponseMessage")
            };
        }

        private static object DbValue(object? value)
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
