using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model.HomePage;
using Service.HomePage.IService;

namespace APIs.HomePage.Controllers;

[ApiController, ApiVersion("1.0"), Route("v{version:apiVersion}/[action]")]
public sealed class RecruitmentController(IRecruitmentService recruitmentService) : ControllerBase
{
    [HttpPost, AllowAnonymous, ValidateModel]
    [RequestSizeLimit(11 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 11 * 1024 * 1024)]
    public Task<DataResponsive<CareerApplicationResponseData>> SubmitCareerApplication(
        [FromForm] CareerApplicationRequestData request, CancellationToken cancellationToken)
    {
        return recruitmentService.SubmitApplicationAsync(request, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
    }
}
