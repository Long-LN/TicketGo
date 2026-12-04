using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Service.Common.IService;
using Service.Common.Models;

namespace Service.Common.Service;

public class LocationService: ILocationService
{
    private readonly ILocationDAO _locationDAO;
    public LocationService(ILocationDAO locationDAO)
    {
        _locationDAO = locationDAO;
    }
    public async Task<DataResponsive<List<LocationCountryDto>>> GetCountries()
    {
        var response = new DataResponsive<List<LocationCountryDto>>();
        try
        {
            var result = _locationDAO.GetCountries();
            response.returnData(result, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            response.returnData(EResponseCode.EXCEPTION);
        }
        return response;
    }
    public async Task<DataResponsive<List<LocationProvinceDto>>> GetProvinces(LocationGetProvince_RequestData requestData)
    {
        var response = new DataResponsive<List<LocationProvinceDto>>();
        try
        {
            var result = _locationDAO.GetProvinces(new LocationGetProvinceRequest { CountryID = requestData.CountryID });
            response.returnData(result, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            response.returnData(EResponseCode.EXCEPTION);
        }
        return response;
    }
    public async Task<DataResponsive<List<LocationWardDto>>> GetWards(LocationGetWard_RequestData requestData)
    {
        var response = new DataResponsive<List<LocationWardDto>>();
        try
        {
            var result = _locationDAO.GetWards(new LocationGetWardRequest { ProvinceID = requestData.ProvinceID });
            response.returnData(result, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            response.returnData(EResponseCode.EXCEPTION);
        }
        return response;
    }
}
