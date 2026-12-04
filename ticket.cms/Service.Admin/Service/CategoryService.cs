using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Service.Admin.IService;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Service.Admin.Service
{
    public class CategoryService : ICategoryService
    {
        private readonly ICategoryDAO _categoryDAO;

        public CategoryService(ICategoryDAO categoryDAO)
        {
            _categoryDAO = categoryDAO;
        }

        public async Task<List<CategoryDTO.Response>> GetListAsync()
        {
            return await _categoryDAO.GetListAsync();
        }
    }
}
