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
    public class ContactSubmissionController : ControllerBase
    {
        private readonly IContactSubmissionService _contactSubmissionService;

        public ContactSubmissionController(IContactSubmissionService contactSubmissionService)
        {
            _contactSubmissionService = contactSubmissionService;
        }

        [HttpPost("list")]
        public Task<DataResponsive<ContactSubmissionGetList_ResponseData>> GetList([FromBody] ContactSubmissionGetList_RequestData requestData)
        {
            return _contactSubmissionService.GetList(requestData);
        }

        [HttpGet("{id}")]
        public Task<DataResponsive<ContactSubmissionGetById_ResponseData>> GetById(long id)
        {
            return _contactSubmissionService.GetById(id);
        }

        [HttpPost("status")]
        public Task<DataResponsive> UpdateStatus([FromBody] ContactSubmissionUpdateStatus_RequestData requestData)
        {
            var currentUser = HttpContext.User.Identity?.Name ?? "Admin"; 
            if (!string.IsNullOrEmpty(requestData.UpdatedBy))
            {
                currentUser = requestData.UpdatedBy;
            }
            return _contactSubmissionService.UpdateStatus(requestData.SubmissionId, requestData, currentUser);
        }

        [HttpPost("delete")]
        public Task<DataResponsive> Delete([FromBody] ContactSubmissionDelete_RequestData requestData)
        {
            var currentUser = HttpContext.User.Identity?.Name ?? "Admin";
            if (!string.IsNullOrEmpty(requestData.DeletedBy))
            {
                currentUser = requestData.DeletedBy;
            }
            return _contactSubmissionService.Delete(requestData.SubmissionId, currentUser);
        }
    }
}
