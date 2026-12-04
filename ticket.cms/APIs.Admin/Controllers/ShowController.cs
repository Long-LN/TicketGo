using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Newtonsoft.Json;
using Service.Admin.IService;

namespace APIs.Admin.Controllers
{
    [Route("v{version:apiVersion}/[action]")]
    [ApiVersion("1.0")]
    [ValidateModel]
    [ApiController]
    public class ShowController : ControllerBase
    {
        private readonly IShowService showService;

        public ShowController(IShowService showService)
        {
            this.showService = showService;
        }

        [HttpPost]
        public async Task<DataResponsive<ShowGetList_ResponseData>> GetListShow([FromBody] ShowGetList_RequestData requestData)
        {
            var response = await showService.GetListShow(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<ShowInsert_ResponseData>> InsertShow([FromBody] ShowInsert_RequestData requestData)
        {
            var response = await showService.InsertShow(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> UpdateShow([FromBody] ShowUpdate_RequestData requestData)
        {
            var response = await showService.UpdateShow(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> DeleteShow([FromBody] ShowDelete_RequestData requestData)
        {
            var response = await showService.DeleteShow(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<ShowGetDetail_ResponseData>> GetDetailShow([FromBody] ShowGetDetail_RequestData requestData)
        {
            var response = await showService.GetDetailShow(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> ChangeStatus([FromBody] ShowChangeStatus_RequestData requestData)
        {
            var response = await showService.ChangeStatus(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<ShowGetCategories_ResponseData>> GetShowCategories([FromBody] ShowGetCategories_RequestData requestData)
        {
            var response = await showService.GetShowCategories(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> AssignCategories([FromBody] ShowCategoryAction_RequestData requestData)
        {
            var response = await showService.AssignCategories(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> RemoveCategories([FromBody] ShowCategoryAction_RequestData requestData)
        {
            var response = await showService.RemoveCategories(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> ReplaceCategories([FromBody] ShowCategoryAction_RequestData requestData)
        {
            var response = await showService.ReplaceCategories(requestData);
            return response;
        }
    }
}
