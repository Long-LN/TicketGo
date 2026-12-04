using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Service.Admin.IService;
using Service.Admin.Service;

namespace APIs.Admin.Controllers
{
    [Route("v{version:apiVersion}/[action]")]
    [ApiVersion("1.0")]
    [ValidateModel]
    [ApiController]
    public class LocationController : ControllerBase
    {
        private readonly ILocationService locationService;

        public LocationController(ILocationService locationService)
        {
            this.locationService = locationService;
        }

        [HttpPost]
        public async Task<DataResponsive<Location_GetCountry_ResponseData>> Location_GetCountries()
        {
            var response = await locationService.Location_GetCountries();
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<Location_GetProvince_ResponseData>> Location_GetProvinces(Location_GetProvince_RequestData requestData)
        {
            var response = await locationService.Location_GetProvinces(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<Location_GetWard_ResponseData>> Location_GetWards(Location_GetWard_RequestData requestData)
        {
            var response = await locationService.Location_GetWards(requestData);
            return response;
        }
    }
}
