using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;

namespace DataAccess.Ticket.DAOImpl;

public class LocationDAOImpl : ILocationDAO
{

    private readonly IMySQLHelper dBHelper;

    public LocationDAOImpl(IMySQLHelperFactory dBHelperFactory)
    {
        this.dBHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
    }
    public List<LocationCountryDto> GetCountries()
    {
        var result = dBHelper.GetListSP<LocationCountryDto>("SP_Location_GetCountries");
        return result;
    }
    public List<LocationProvinceDto> GetProvinces(LocationGetProvinceRequest request) 
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_CountryID", request.CountryID)
            .Build();
        var result = dBHelper.GetListSP<LocationProvinceDto>("SP_Location_GetProvinces", pars);
        return result;
    }
    public List<LocationWardDto> GetWards(LocationGetWardRequest request)
    {
        var pars = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_ProvinceID", request.ProvinceID)
            .Build();
        var result = dBHelper.GetListSP<LocationWardDto>("SP_Location_GetWards", pars);
        return result;
    }
}
