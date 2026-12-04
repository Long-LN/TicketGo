using APIClient.Ticket.Admin.Models.RequestData;
using APIClient.Ticket.Admin.Models.ResponseData;
using Lib.Utils;

namespace APIClient.Ticket.Admin.IAPIClient
{
    public interface ITicketClient
    {
        Task<DataResponsive> RevokeTicketLocal(ClientRequest.TicketAPIsAdmin.TicketRevokeLocal requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.TicketShowDropdown>> GetTicketShowDropdown(ClientRequest.TicketAPIsAdmin.TicketShowDropdown requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.TicketScheduleDropdown>> GetTicketScheduleDropdown(ClientRequest.TicketAPIsAdmin.TicketScheduleDropdown requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.TicketStatusOptions>> GetTicketStatusOptions(ClientRequest.TicketAPIsAdmin.TicketStatusOptions requestData);
        Task<ClientResponse.TicketAPIsAdmin.TicketGetList> GetListTicket(ClientRequest.TicketAPIsAdmin.TicketGetList requestData);
        Task<ClientResponse.TicketAPIsAdmin.TicketGetDetail> GetDetailTicket(ClientRequest.TicketAPIsAdmin.TicketGetDetail requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.TicketCancel>> CancelTicket(ClientRequest.TicketAPIsAdmin.TicketCancel requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.TicketRefundFailed>> RefundFailedTicket(ClientRequest.TicketAPIsAdmin.TicketRefundFailed requestData);
    }
}
