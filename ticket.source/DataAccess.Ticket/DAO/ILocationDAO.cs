using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO;

public interface ILocationDAO
{
    List<LocationCountryDto> GetCountries();
    List<LocationProvinceDto> GetProvinces(LocationGetProvinceRequest locationGetWardRequest);
    List<LocationWardDto> GetWards(LocationGetWardRequest request);
}
