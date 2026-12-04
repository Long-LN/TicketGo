using Lib.Utils;
using Model.Admin;
using System;
using System.Collections.Generic;
using System.Text;

namespace Service.Admin.IService
{
    public interface ILocationService
    {
        Task<DataResponsive<Location_GetCountry_ResponseData>> Location_GetCountries();
        Task<DataResponsive<Location_GetProvince_ResponseData>> Location_GetProvinces(Location_GetProvince_RequestData requestData);
        Task<DataResponsive<Location_GetWard_ResponseData>> Location_GetWards(Location_GetWard_RequestData requestData);
    }
}
