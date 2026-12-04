using System.Collections.Generic;
using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Service.Admin.IService;
namespace APIs.Admin.Controllers;

[Route("v{version:apiVersion}/[action]")]
[ApiVersion("1.0")]
[ValidateModel]
[ApiController]
public class VenueController : ControllerBase
{
    private readonly IVenueService service;
    public VenueController(IVenueService service) { this.service = service; }
    [HttpPost] public DataResponsive<VenueListResponse> GetVenueList([FromBody] VenueListRequest request)
    {
        return service.GetList(request);
    }
    [HttpPost] public DataResponsive<VenueDetailResponse> GetVenueById([FromBody] VenueIdRequest request)
    {
        return service.GetById(request);
    }
    [HttpPost] public DataResponsive<List<VenueDropdownItem>> GetVenueDropdown()
    {
        return service.GetDropdown();
    }
    [HttpPost] public DataResponsive<VenueSaveResponse> SaveVenue([FromBody] VenueSaveRequest request)
    {
        return service.Save(request);
    }
    [HttpPost] public DataResponsive DeleteVenue([FromBody] VenueIdRequest request)
    {
        return service.Delete(request);
    }
}
