using Lib.Utils;
using Microsoft.AspNetCore.Mvc;
using Service.Admin.IService;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace APIs.Admin.Controllers
{
    [Route("v{version:apiVersion}/[action]")]
    [ApiVersion("1.0")]
    [ApiController]
    public class CategoryController : ControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoryController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        [HttpPost]
        public async Task<DataResponsive<List<DataAccess.Ticket.DTO.CategoryDTO.Response>>> GetListCategory()
        {
            var result = await _categoryService.GetListAsync();
            return new DataResponsive<List<DataAccess.Ticket.DTO.CategoryDTO.Response>>
            {
                ResponseCode = 1,
                Data = result
            };
        }
    }
}
