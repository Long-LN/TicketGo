using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Service.Admin.IService;
using System.Threading.Tasks;

namespace APIs.Admin.Controllers
{
    [Route("v{version:apiVersion}/[action]")]
    [ApiVersion("1.0")]
    [ValidateModel]
    [ApiController]
    public class ItemController : ControllerBase
    {
        private readonly IItemService itemService;

        public ItemController(IItemService itemService)
        {
            this.itemService = itemService;
        }

        [HttpPost]
        public async Task<DataResponsive<ItemGetListAll_ResponseData>> GetItemListAll([FromBody] ItemGetListAll_RequestData requestData) 
            => await itemService.GetItemListAll(requestData);
    }
}
