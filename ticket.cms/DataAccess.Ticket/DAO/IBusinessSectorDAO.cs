using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO;

public interface IBusinessSectorDAO
{
    BusinessSectorListResult GetList(BusinessSectorListRequest request);
    BusinessSectorDto? GetById(int sectorId);
    BusinessSectorInsertResult Insert(BusinessSectorSaveRequest request);
    BaseActionResponse Update(BusinessSectorSaveRequest request);
    BaseActionResponse Delete(int sectorId, string deletedBy);
}
