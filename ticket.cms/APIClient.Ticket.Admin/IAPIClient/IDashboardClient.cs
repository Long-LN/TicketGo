using APIClient.Ticket.Admin.Models.RequestData;
using APIClient.Ticket.Admin.Models.ResponseData;
using Lib.Utils;

namespace APIClient.Ticket.Admin.IAPIClient
{
    public interface IDashboardClient
    {
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.DashboardOverview>> GetDashboardOverview(ClientRequest.TicketAPIsAdmin.DashboardOverview requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.DashboardSalesVelocity>> GetDashboardSalesVelocity(ClientRequest.TicketAPIsAdmin.DashboardSalesVelocity requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.DashboardOccupancyHeatmap>> GetDashboardOccupancyHeatmap(ClientRequest.TicketAPIsAdmin.DashboardOccupancyHeatmap requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.DashboardChannelDemographics>> GetDashboardChannelDemographics(ClientRequest.TicketAPIsAdmin.DashboardChannelDemographics requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.DashboardFinanceRecon>> GetDashboardFinanceRecon(ClientRequest.TicketAPIsAdmin.DashboardFinanceRecon requestData);
    }
}
