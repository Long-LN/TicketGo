using APIClient.Ticket.Admin.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace APIClient.Ticket.Admin.IAPIClient
{
    public interface ICategoryClient
    {
        Task<List<ClientResponse.TicketAPIsAdmin.CategoryDto>> GetListCategory();
    }
}
