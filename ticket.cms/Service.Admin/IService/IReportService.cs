using Lib.Utils;
using Model.Admin;
using System.Threading.Tasks;

namespace Service.Admin.IService
{
    public interface IReportService
    {
        Task<DataResponsive<ReportSalesSummary_ResponseData>> GetSalesSummary(ReportSalesSummary_RequestData requestData);
        Task<DataResponsive<ReportSalesDetail_ResponseData>> GetSalesDetail(ReportSalesDetail_RequestData requestData);
        Task<DataResponsive<ReportCancelDetail_ResponseData>> GetCancelDetail(ReportCancelDetail_RequestData requestData);
    }
}
