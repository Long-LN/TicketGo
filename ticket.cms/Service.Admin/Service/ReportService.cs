using DataAccess.Ticket.DAO;
using Lib.Utils;
using Model.Admin;
using Model.Admin;
using Service.Admin.IService;
using System.Threading.Tasks;
using System;
using Lib.Utils.Enum;

namespace Service.Admin.Service
{
    public class ReportService : IReportService
    {
        private readonly IReportDAO reportDAO;

        public ReportService(IReportDAO reportDAO)
        {
            this.reportDAO = reportDAO;
        }

        public async Task<DataResponsive<ReportSalesSummary_ResponseData>> GetSalesSummary(ReportSalesSummary_RequestData requestData)
        {
            try
            {
                var response = reportDAO.Report_RevenueSummary(
                    requestData.FromDate,
                    requestData.ToDate,
                    requestData.ShowID,
                    requestData.ScheduleID,
                    requestData.KeyWord,
                    requestData.PageIndex,
                    requestData.PageSize,
                    requestData.AccountName,
                    out int totalRecords,
                    out int code,
                    out string message
                );

                if (code > 0)
                {

                    return new DataResponsive<ReportSalesSummary_ResponseData>().returnData(new ReportSalesSummary_ResponseData
                    {
                        TotalRecords = totalRecords,
                        Data = response
                    }, EResponseCode.SUCCESS);
                }
                return new DataResponsive<ReportSalesSummary_ResponseData>().returnData(code, message);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return new DataResponsive<ReportSalesSummary_ResponseData>().returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<ReportSalesDetail_ResponseData>> GetSalesDetail(ReportSalesDetail_RequestData requestData)
        {
            try
            {
                var response = reportDAO.Report_SalesDetail(
                    requestData.FromDate,
                    requestData.ToDate,
                    requestData.ShowID,
                    requestData.ScheduleID,
                    requestData.KeyWord,
                    requestData.PageIndex,
                    requestData.PageSize,
                    requestData.AccountName,
                    out int totalRecords,
                    out int code,
                    out string message
                );

                if (code > 0)
                {
                    return new DataResponsive<ReportSalesDetail_ResponseData>().returnData(new ReportSalesDetail_ResponseData
                    {
                        TotalRecords = totalRecords,
                        Data = response
                    }, EResponseCode.SUCCESS);
                }
                return new DataResponsive<ReportSalesDetail_ResponseData>().returnData(code, message);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return new DataResponsive<ReportSalesDetail_ResponseData>().returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<ReportCancelDetail_ResponseData>> GetCancelDetail(ReportCancelDetail_RequestData requestData)
        {
            try
            {
                var response = reportDAO.Report_CancelDetail(
                    requestData.FromDate,
                    requestData.ToDate,
                    requestData.ShowID,
                    requestData.ScheduleID,
                    requestData.CancelType,
                    requestData.KeyWord,
                    requestData.PageIndex,
                    requestData.PageSize,
                    requestData.AccountName,
                    out int totalRecords,
                    out int code,
                    out string message
                );

                if (code > 0)
                {
                    return new DataResponsive<ReportCancelDetail_ResponseData>().returnData(new ReportCancelDetail_ResponseData
                    {
                        TotalRecords = totalRecords,
                        Data = response
                    }, EResponseCode.SUCCESS);
                }
                return new DataResponsive<ReportCancelDetail_ResponseData>().returnData(code, message);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return new DataResponsive<ReportCancelDetail_ResponseData>().returnData(EResponseCode.EXCEPTION);
            }
        }
    }
}
