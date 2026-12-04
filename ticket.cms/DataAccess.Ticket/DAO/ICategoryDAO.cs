using DataAccess.Ticket.DTO;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DataAccess.Ticket.DAO
{
    public interface ICategoryDAO
    {
        Task<List<CategoryDTO.Response>> GetListAsync();
    }
}
