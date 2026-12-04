using DataAccess.Ticket.DTO;
using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DAO
{
    public interface IReportDAO
    {
        #region Báo cáo tổng hợp
        ReportSalesSummaryResponse Report_RevenueSummary(DateTime fromDate, DateTime toDate, int? showID, int? scheduleID, string? keyWord, int pageNumber, int pageSize, string logID,
            out int totalRecords, out int code, out string message);
        #endregion


        #region Báo cáo chi tiết bán vé
        ReportSalesDetailResponse Report_SalesDetail(DateTime fromDate, DateTime toDate, int? showID, int? scheduleID, string? keyWord, int pageNumber, int pageSize, string logID,
            out int totalRecords,out int code, out string message);
        #endregion

        #region Báo cáo chi tiết hủy vé
        ReportCancelDetailResponse Report_CancelDetail(DateTime fromDate, DateTime toDate, int? showID, int? scheduleID, string? cancelType, string? keyword, int pageNumber, int pageSize, string logID,
            out int totalRecords, out int code, out string message);
        #endregion
    }
}
