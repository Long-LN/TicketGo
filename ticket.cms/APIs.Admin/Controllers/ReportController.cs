using Lib.Utils;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Service.Admin.IService;
using System.Threading.Tasks;
using Lib.Utils.Models;

namespace APIs.Admin.Controllers
{
    [Route("v{version:apiVersion}/[action]")]
    [ApiVersion("1.0")]
    [ValidateModel]
    [ApiController]
    public class ReportController : ControllerBase
    {
        private readonly IReportService reportService;

        public ReportController(IReportService reportService)
        {
            this.reportService = reportService;
        }

        [HttpPost]
        public async Task<DataResponsive<ReportSalesSummary_ResponseData>> GetSalesSummary([FromBody] ReportSalesSummary_RequestData requestData)
        {
            var response = await reportService.GetSalesSummary(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<ReportSalesDetail_ResponseData>> GetSalesDetail([FromBody] ReportSalesDetail_RequestData requestData)
        {
            var response = await reportService.GetSalesDetail(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<ReportCancelDetail_ResponseData>> GetCancelDetail([FromBody] ReportCancelDetail_RequestData requestData)
        {
            var response = await reportService.GetCancelDetail(requestData);
            return response;
        }
    }
}
