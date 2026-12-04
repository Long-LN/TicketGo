using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Model.HomePage;
using Service.HomePage.IService;

namespace APIs.HomePage.Controllers
{
    [Route("v{version:apiVersion}/[action]")]
    [ApiController]
    [ApiVersion("1.0")]
    public class ServiceSystemController : ControllerBase
    {
        private readonly IHomePageService homePageService;

        public ServiceSystemController(IHomePageService homePageService)
        {
            this.homePageService = homePageService;
        }

        /// <summary>Lấy banner và danh sách dịch vụ cho trang Hệ thống dịch vụ.</summary>
        [HttpPost]
        [ValidateModel]
        public async Task<DataResponsive<ServiceSystemContentModel>> GetServiceSystemContent(
            [FromBody] ServiceSystemListRequestData request, CancellationToken cancellationToken)
        {
            return await homePageService.GetServiceSystemContent(request, cancellationToken);
        }

        /// <summary>Lấy danh sách dịch vụ public, phân trang theo thứ tự trên CMS.</summary>
        [HttpPost]
        [ValidateModel]
        public async Task<DataResponsive<PagingResponse<SiteServiceModel>>> GetServiceSystemList(
            [FromBody] ServiceSystemListRequestData request, CancellationToken cancellationToken)
        {
            return await homePageService.GetServiceSystemList(request, cancellationToken);
        }

        /// <summary>Lấy chi tiết một dịch vụ thuộc danh sách public.</summary>
        [HttpPost]
        [ValidateModel]
        public async Task<DataResponsive<SiteServiceModel>> GetServiceSystemDetail(
            [FromBody] ServiceSystemDetailRequestData request, CancellationToken cancellationToken)
        {
            return await homePageService.GetServiceSystemDetail(request, cancellationToken);
        }
    }
}
