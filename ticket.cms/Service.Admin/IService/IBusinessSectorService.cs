using Lib.Utils;
using Model.Admin;

namespace Service.Admin.IService;

public interface IBusinessSectorService
{
    Task<DataResponsive<BusinessSectorGetList_ResponseData>> GetList(BusinessSectorGetList_RequestData request);
    Task<DataResponsive<BusinessSectorGetById_ResponseData>> GetById(BusinessSectorGetById_RequestData request);
    Task<DataResponsive<BusinessSectorInsert_ResponseData>> Insert(BusinessSectorInsert_RequestData request, string auditUser);
    Task<DataResponsive> Update(BusinessSectorUpdate_RequestData request, string auditUser);
    Task<DataResponsive> Delete(BusinessSectorDelete_RequestData request, string auditUser);
}
