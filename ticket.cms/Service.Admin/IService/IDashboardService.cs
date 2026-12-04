using Lib.Utils;
using Model.Admin;

namespace Service.Admin.IService
{
    public interface IDashboardService
    {
        Task<DataResponsive<DashboardOverview_ResponseData>> GetDashboardOverview(DashboardOverview_RequestData requestData);
        Task<DataResponsive<DashboardSalesVelocity_ResponseData>> GetDashboardSalesVelocity(DashboardSalesVelocity_RequestData requestData);
        Task<DataResponsive<DashboardOccupancyHeatmap_ResponseData>> GetDashboardOccupancyHeatmap(DashboardOccupancyHeatmap_RequestData requestData);
        Task<DataResponsive<DashboardChannelDemographics_ResponseData>> GetDashboardChannelDemographics(DashboardChannelDemographics_RequestData requestData);
        Task<DataResponsive<DashboardFinanceRecon_ResponseData>> GetDashboardFinanceRecon(DashboardFinanceRecon_RequestData requestData);
    }
}
