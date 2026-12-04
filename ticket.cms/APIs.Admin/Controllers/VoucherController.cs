using System.Threading.Tasks;
using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Service.Admin.IService;

namespace APIs.Admin.Controllers
{
    [Route("v{version:apiVersion}/[controller]")]
    [ApiVersion("1.0")]
    [ValidateModel]

    [ApiController]
    public class VoucherController : ControllerBase
    {
        private readonly IVoucherService _voucherService;

        public VoucherController(IVoucherService voucherService)
        {
            _voucherService = voucherService;
        }

        [HttpPost("list")]
        public Task<DataResponsive<VoucherGetListResponseModel>> GetList([FromBody] VoucherGetListRequestModel requestData)
        {
            return _voucherService.GetList(requestData);
        }

        [HttpGet("{id}")]
        public Task<DataResponsive<VoucherGetByIdResponseModel>> GetById(long id)
        {
            return _voucherService.GetById(id);
        }

        [HttpPost("usage-history")]
        public Task<DataResponsive<VoucherGetUsageHistoryResponseModel>> GetUsageHistory([FromBody] VoucherGetUsageHistoryRequestModel requestData)
        {
            return _voucherService.GetUsageHistory(requestData);
        }

        [HttpPost("save")]
        public Task<DataResponsive> Save([FromBody] VoucherSaveRequestModel requestData)
        {
            var currentUser = string.IsNullOrWhiteSpace(requestData.UserAction) ? "system" : requestData.UserAction;
            return _voucherService.Save(requestData, currentUser);
        }

        [HttpPost("status")]
        public Task<DataResponsive> ChangeStatus([FromBody] VoucherChangeStatusRequestModel requestData)
        {
            var currentUser = string.IsNullOrWhiteSpace(requestData.UserAction) ? "system" : requestData.UserAction;
            return _voucherService.ChangeStatus(requestData, currentUser);
        }

        [HttpPost("delete")]
        public Task<DataResponsive> Delete([FromBody] VoucherDeleteRequestModel requestData)
        {
            var currentUser = string.IsNullOrWhiteSpace(requestData.UserAction) ? "system" : requestData.UserAction;
            return _voucherService.Delete(requestData, currentUser);
        }

        [HttpPost("toggle-visible")]
        public Task<DataResponsive> ToggleVisible([FromBody] VoucherToggleVisibleRequestModel requestData)
        {
            var currentUser = string.IsNullOrWhiteSpace(requestData.UserAction) ? "system" : requestData.UserAction;
            return _voucherService.ToggleVisible(requestData, currentUser);
        }

        [HttpPost("audience-members")]
        public Task<DataResponsive<VoucherGetAudienceMembersResponseModel>> GetAudienceMembers([FromBody] VoucherGetAudienceMembersRequestModel requestData)
        {
            return _voucherService.GetAudienceMembers(requestData);
        }
    }
}
