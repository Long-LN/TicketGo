using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO
{
    public interface IDashboardDAO
    {
        GetDashboardOverviewRawResponse GetDashboardOverview(GetDashboardOverviewRequest requestData);
        GetDashboardAdminRawResponse GetDashboardAdminOverview(GetDashboardAdminRequest requestData);
        GetDashboardSalesVelocityRawResponse GetDashboardSalesVelocity(GetDashboardSalesVelocityRequest requestData);
        GetDashboardOccupancyHeatmapRawResponse GetDashboardOccupancyHeatmap(GetDashboardOccupancyHeatmapRequest requestData);
        GetDashboardChannelDemographicsRawResponse GetDashboardChannelDemographics(GetDashboardChannelDemographicsRequest requestData);
        GetDashboardFinanceReconRawResponse GetDashboardFinanceRecon(GetDashboardFinanceReconRequest requestData);
    }
}
