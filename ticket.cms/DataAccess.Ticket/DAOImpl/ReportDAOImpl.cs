using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using Lib.Utils.Enum;
using System;
using System.Collections.Generic;
using MySqlConnector;
using System.Text;

namespace DataAccess.Ticket.DAOImpl
{
    public class ReportDAOImpl : IReportDAO
    {
        private readonly IMySQLHelper dbHelper;

        public ReportDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            this.dbHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        }

        #region Báo cáo tổng hợp
        public ReportSalesSummaryResponse Report_RevenueSummary(DateTime fromDate, DateTime toDate, int? showID, int? scheduleID, string? keyWord, int pageNumber, int pageSize, string logID,
            out int totalRecords, out int code, out string message)
        {
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_FromDate", fromDate)
                    .AddInput("p_ToDate", toDate)
                    .AddInput("p_ShowID", showID)
                    .AddInput("p_ScheduleId", scheduleID)
                    .AddInput("p_Keyword", keyWord)
                    .AddInput("p_PageNumber", pageNumber)
                    .AddInput("p_PageSize", pageSize)
                    .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                    .Build();
                var results = dbHelper.GetMultipleListsSP("CMS_SP_Report_RevenueSummary", pars,
                    typeof(ReportSalesSummary), // RS1
                    typeof(ReportSalesSummaryFooter) // RS2
                );

                var response = new ReportSalesSummaryResponse();
                if (results != null && results.Count >= 2)
                {
                    response.GridData = (List<ReportSalesSummary>)results[0];
                    var footerList = (List<ReportSalesSummaryFooter>)results[1];
                    if (footerList != null && footerList.Count > 0)
                        response.Footer = footerList[0];
                }

                totalRecords = pars.GetValue<int>("p_TotalRecords");
                code = (int)pars.GetValue<long>("p_ResponseCode");
                message = pars.GetValue<string>("p_ResponseMessage") ?? "";
                return response;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                totalRecords = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                code = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                message = EResponseCode.EXCEPTION_DATABASE_CONNECT.Description;
                return new ReportSalesSummaryResponse();
            }
        }
        #endregion


        #region Báo cáo chi tiết bán vé
        public ReportSalesDetailResponse Report_SalesDetail(DateTime fromDate, DateTime toDate, int? showID, int? scheduleID, string? keyWord, int pageNumber, int pageSize, string logID,
            out int totalRecords, out int code, out string message)
        {
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_FromDate", fromDate)
                    .AddInput("p_ToDate", toDate)
                    .AddInput("p_ShowID", showID)
                    .AddInput("p_ScheduleId", scheduleID)
                    .AddInput("p_Keyword", keyWord)
                    .AddInput("p_PageNumber", pageNumber)
                    .AddInput("p_PageSize", pageSize)
                    .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                    .Build();
                
                var results = dbHelper.GetMultipleListsSP("CMS_SP_Report_SalesDetail", pars, 
                    typeof(ReportSalesDetail), // RS1
                    typeof(ReportSalesDetailFooter) // RS2
                );

                var response = new ReportSalesDetailResponse();
                if (results != null && results.Count >= 2)
                {
                    response.GridData = (List<ReportSalesDetail>)results[0];
                    var footerList = (List<ReportSalesDetailFooter>)results[1];
                    if (footerList != null && footerList.Count > 0)
                        response.Footer = footerList[0];
                }

                totalRecords = pars.GetValue<int>("p_TotalRecords");
                code = (int)pars.GetValue<long>("p_ResponseCode");
                message = pars.GetValue<string>("p_ResponseMessage") ?? "";
                return response;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                totalRecords = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                code = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                message = EResponseCode.EXCEPTION_DATABASE_CONNECT.Description;
                return new ReportSalesDetailResponse();
            }
        }
        #endregion

        #region Báo cáo chi tiết hủy vé
        public ReportCancelDetailResponse Report_CancelDetail(DateTime fromDate, DateTime toDate, int? showID, int? scheduleID, string? cancelType, string? keyword
            , int pageNumber, int pageSize, string logID, out int totalRecords, out int code, out string message)
        {
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_FromDate", fromDate)
                    .AddInput("p_ToDate", toDate)
                    .AddInput("p_ShowID", showID)
                    .AddInput("p_ScheduleId", scheduleID)
                    .AddInput("p_Keyword", keyword)
                    .AddInput("p_CancelType", cancelType)
                    .AddInput("p_PageNumber", pageNumber)
                    .AddInput("p_PageSize", pageSize)
                    .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                    .Build();

                var results = dbHelper.GetMultipleListsSP("CMS_SP_Report_CancelDetail", pars,
                    typeof(ReportCancelDetail), // RS1
                    typeof(ReportCancelDetailFooter) // RS2
                );

                var response = new ReportCancelDetailResponse();
                if (results != null && results.Count >= 2)
                {
                    if (results[0] is List<ReportCancelDetail> gridList0)
                    {
                        response.GridData = gridList0;
                    }

                    if (results[1] is List<ReportCancelDetailFooter> footerList && footerList.Count > 0)
                    {
                        response.Footer = footerList[0];
                    }
                }

                totalRecords = pars.GetValue<int>("p_TotalRecords");
                code = (int)pars.GetValue<long>("p_ResponseCode");
                message = pars.GetValue<string>("p_ResponseMessage") ?? "";
                return response;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, logID);
                totalRecords = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                code = EResponseCode.EXCEPTION_DATABASE_CONNECT.Id;
                message = EResponseCode.EXCEPTION_DATABASE_CONNECT.Description;
                return new ReportCancelDetailResponse();
            }
        }
        #endregion
    }
}
