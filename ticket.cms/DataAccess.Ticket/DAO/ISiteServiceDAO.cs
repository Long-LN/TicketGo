using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO;

public interface ISiteServiceDAO
{
    SiteServiceListResult GetList(SiteServiceListRequest request);
    SiteServiceDto? GetById(int serviceId);
    SiteServiceInsertResult Insert(SiteServiceSaveRequest request);
    BaseActionResponse Update(SiteServiceSaveRequest request);
    BaseActionResponse Delete(int serviceId, string deletedBy);
    BaseActionResponse BatchReorder(IReadOnlyList<SiteServiceReorderRequest> items, string updatedBy);
}
