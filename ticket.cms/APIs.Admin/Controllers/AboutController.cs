using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Service.Admin.IService;

namespace APIs.Admin.Controllers
{
    [Route("v{version:apiVersion}/[action]")]
    [ApiVersion("1.0")]
    [ValidateModel]
    [ApiController]
    public class AboutController : ControllerBase
    {
        private readonly IAboutService aboutService;

        public AboutController(IAboutService aboutService)
        {
            this.aboutService = aboutService;
        }

        [HttpPost]
        public Task<DataResponsive<AboutGet_ResponseData>> GetAbout()
        {
            return aboutService.GetAbout();
        }

        [HttpPost]
        public Task<DataResponsive> UpdateAbout([FromBody] AboutUpdate_RequestData requestData)
        {
            return aboutService.UpdateAbout(requestData);
        }
    }
}
