using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Service.Admin.IService;

namespace APIs.Admin.Controllers;

[Route("v{version:apiVersion}/[action]")]
[ApiVersion("1.0")]
[ApiController]
[ValidateModel]
public sealed class ContentMediaController(IContentMediaService service) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> ContentMedia_Register([FromBody] ContentMediaActor_RequestData request)
    {
        try
        {
            return Ok(await service.Register(request.FullPath, request.FilePath, request.Actor));
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
    }

    [HttpPost]
    public async Task<IActionResult> ContentMedia_Discard([FromBody] ContentMediaActor_RequestData request)
    {
        try
        {
            return Ok(await service.Discard(request.FullPath, request.FilePath, request.Actor));
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
    }
}
