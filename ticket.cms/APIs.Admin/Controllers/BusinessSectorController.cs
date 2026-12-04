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
public sealed class BusinessSectorController : ControllerBase
{
    private readonly IBusinessSectorService service;

    public BusinessSectorController(IBusinessSectorService service)
    {
        this.service = service;
    }

    [HttpPost]
    public Task<DataResponsive<BusinessSectorGetList_ResponseData>> BusinessSector_GetList(
        [FromBody] BusinessSectorGetList_RequestData request)
    {
        return service.GetList(request);
    }

    [HttpPost]
    public Task<DataResponsive<BusinessSectorGetById_ResponseData>> BusinessSector_GetById(
        [FromBody] BusinessSectorGetById_RequestData request)
    {
        return service.GetById(request);
    }

    [HttpPost]
    public Task<DataResponsive<BusinessSectorInsert_ResponseData>> BusinessSector_Insert(
        [FromBody] BusinessSectorInsert_RequestData request)
    {
        if (string.IsNullOrWhiteSpace(request.CreatedBy))
        {
            return Task.FromResult(new DataResponsive<BusinessSectorInsert_ResponseData>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }

        return service.Insert(request, request.CreatedBy);
    }

    [HttpPost]
    public Task<DataResponsive> BusinessSector_Update(
        [FromBody] BusinessSectorUpdate_RequestData request)
    {
        if (string.IsNullOrWhiteSpace(request.UpdatedBy))
        {
            return Task.FromResult(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }

        return service.Update(request, request.UpdatedBy);
    }

    [HttpPost]
    public Task<DataResponsive> BusinessSector_Delete(
        [FromBody] BusinessSectorDelete_RequestData request)
    {
        if (string.IsNullOrWhiteSpace(request.DeletedBy))
        {
            return Task.FromResult(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }

        return service.Delete(request, request.DeletedBy);
    }

}
