using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Service.Admin.IService;

namespace APIs.Admin.Controllers;

[Route("v{version:apiVersion}/[action]")]
[ApiVersion("1.0")]
[ValidateModel]
[ApiController]
public sealed class SiteServiceController : ControllerBase
{
    private readonly ISiteServiceService service;

    public SiteServiceController(ISiteServiceService service)
    {
        this.service = service;
    }

    [HttpPost]
    public Task<DataResponsive<SiteServiceGetList_ResponseData>> SiteService_GetList(
        [FromBody] SiteServiceGetList_RequestData request)
    {
        return service.GetList(request);
    }

    [HttpPost]
    public Task<DataResponsive<SiteServiceGetById_ResponseData>> SiteService_GetById(
        [FromBody] SiteServiceGetById_RequestData request)
    {
        return service.GetById(request);
    }

    [HttpPost]
    public Task<DataResponsive<SiteServiceInsert_ResponseData>> SiteService_Insert(
        [FromBody] SiteServiceInsert_RequestData request)
    {
        if (string.IsNullOrWhiteSpace(request.CreatedBy))
        {
            return Task.FromResult(new DataResponsive<SiteServiceInsert_ResponseData>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }

        return service.Insert(request, request.CreatedBy);
    }

    [HttpPost]
    public Task<DataResponsive> SiteService_Update(
        [FromBody] SiteServiceUpdate_RequestData request)
    {
        if (string.IsNullOrWhiteSpace(request.UpdatedBy))
        {
            return Task.FromResult(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }

        return service.Update(request, request.UpdatedBy);
    }

    [HttpPost]
    public Task<DataResponsive> SiteService_Delete(
        [FromBody] SiteServiceDelete_RequestData request)
    {
        if (string.IsNullOrWhiteSpace(request.DeletedBy))
        {
            return Task.FromResult(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }

        return service.Delete(request, request.DeletedBy);
    }

    [HttpPost]
    public Task<DataResponsive> SiteService_BatchReorder(
        [FromBody] SiteServiceBatchReorder_RequestData request)
    {
        if (string.IsNullOrWhiteSpace(request.UpdatedBy))
        {
            return Task.FromResult(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }

        return service.BatchReorder(request, request.UpdatedBy);
    }
}
