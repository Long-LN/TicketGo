using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Service.Admin.IService;

namespace APIs.Admin.Controllers
{
    [Route("v{version:apiVersion}/[action]")]
    [ApiVersion("1.0")]
    [ValidateModel]
    [ApiController]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            this.dashboardService = dashboardService;
        }

        [HttpPost]
        public Task<DataResponsive<DashboardOverview_ResponseData>> GetDashboardOverview([FromBody] DashboardOverview_RequestData requestData)
        {
            return dashboardService.GetDashboardOverview(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<DashboardSalesVelocity_ResponseData>> GetDashboardSalesVelocity([FromBody] DashboardSalesVelocity_RequestData requestData)
        {
            return dashboardService.GetDashboardSalesVelocity(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<DashboardOccupancyHeatmap_ResponseData>> GetDashboardOccupancyHeatmap([FromBody] DashboardOccupancyHeatmap_RequestData requestData)
        {
            return dashboardService.GetDashboardOccupancyHeatmap(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<DashboardChannelDemographics_ResponseData>> GetDashboardChannelDemographics([FromBody] DashboardChannelDemographics_RequestData requestData)
        {
            return dashboardService.GetDashboardChannelDemographics(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<DashboardFinanceRecon_ResponseData>> GetDashboardFinanceRecon([FromBody] DashboardFinanceRecon_RequestData requestData)
        {
            return dashboardService.GetDashboardFinanceRecon(requestData);
        }
    }
}
