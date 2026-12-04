using System.Collections.Generic;
using System.Threading.Tasks;

namespace Service.Admin.IService
{
    public interface ICategoryService
    {
        Task<List<DataAccess.Ticket.DTO.CategoryDTO.Response>> GetListAsync();
    }
}
