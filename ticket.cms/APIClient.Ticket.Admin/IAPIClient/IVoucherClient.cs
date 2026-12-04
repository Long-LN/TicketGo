using APIClient.Ticket.Admin.Models;
using Lib.Utils;
using System.Threading.Tasks;

namespace APIClient.Ticket.Admin.IAPIClient
{
    public interface IVoucherClient
    {
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.VoucherGetListResponse>> GetList(ClientRequest.TicketAPIsAdmin.VoucherGetList requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.VoucherGetByIdResponse>> GetById(long voucherId);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.VoucherGetUsageHistoryResponse>> GetUsageHistory(ClientRequest.TicketAPIsAdmin.VoucherGetUsageHistory requestData);
        Task<DataResponsive> Save(ClientRequest.TicketAPIsAdmin.VoucherSave requestData);
        Task<DataResponsive> ChangeStatus(ClientRequest.TicketAPIsAdmin.VoucherChangeStatus requestData);
        Task<DataResponsive> Delete(ClientRequest.TicketAPIsAdmin.VoucherDelete requestData);
        Task<DataResponsive> ToggleVisible(ClientRequest.TicketAPIsAdmin.VoucherToggleVisible requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.VoucherGetAudienceMembersResponse>> GetAudienceMembers(ClientRequest.TicketAPIsAdmin.VoucherGetAudienceMembers requestData);
    }
}
