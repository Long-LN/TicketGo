using APIClient.Ticket.Admin.Models;
using Lib.Utils;
using System.Threading.Tasks;

namespace APIClient.Ticket.Admin.IAPIClient
{
    public interface IItemClient
    {
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ItemGetListAll>> GetItemListAll(ClientRequest.TicketAPIsAdmin.ItemGetListAll requestData);
    }
}
