using DataAccess.Ticket.DTO;
using Lib.Utils;
using Service.Common.Models;

namespace Service.Common.IService;

public interface ILocationService
{
    Task<DataResponsive<List<LocationCountryDto>>> GetCountries();
    Task<DataResponsive<List<LocationProvinceDto>>> GetProvinces(LocationGetProvince_RequestData requestData);
    Task<DataResponsive<List<LocationWardDto>>> GetWards(LocationGetWard_RequestData requestData);
}
