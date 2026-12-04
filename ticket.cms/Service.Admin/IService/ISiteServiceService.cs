using Lib.Utils;
using Model.Admin;

namespace Service.Admin.IService;

public interface ISiteServiceService
{
    Task<DataResponsive<SiteServiceGetList_ResponseData>> GetList(SiteServiceGetList_RequestData request);
    Task<DataResponsive<SiteServiceGetById_ResponseData>> GetById(SiteServiceGetById_RequestData request);
    Task<DataResponsive<SiteServiceInsert_ResponseData>> Insert(SiteServiceInsert_RequestData request, string auditUser);
    Task<DataResponsive> Update(SiteServiceUpdate_RequestData request, string auditUser);
    Task<DataResponsive> Delete(SiteServiceDelete_RequestData request, string auditUser);
    Task<DataResponsive> BatchReorder(SiteServiceBatchReorder_RequestData request, string auditUser);
}
