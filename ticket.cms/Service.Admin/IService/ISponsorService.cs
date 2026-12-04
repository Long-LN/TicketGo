using Lib.Utils;
using Model.Admin;

namespace Service.Admin.IService
{
    public interface ISponsorService
    {
        Task<DataResponsive<SponsorGetList_ResponseData>> GetListSponsor(SponsorGetList_RequestData requestData);
        Task<DataResponsive<SponsorGetDetail_ResponseData>> GetDetailSponsor(SponsorGetDetail_RequestData requestData);
        Task<DataResponsive<SponsorInsert_ResponseData>> InsertSponsor(SponsorInsert_RequestData requestData);
        Task<DataResponsive> UpdateSponsor(SponsorUpdate_RequestData requestData);
        Task<DataResponsive> DeleteSponsor(SponsorDelete_RequestData requestData);
    }
}
