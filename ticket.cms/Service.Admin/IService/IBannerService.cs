using Lib.Utils;
using Model.Admin;

namespace Service.Admin.IService
{
    public interface IBannerService
    {
        Task<DataResponsive<BannerGetList_ResponseData>> GetListBanner(BannerGetList_RequestData requestData);
        Task<DataResponsive<BannerGetDetail_ResponseData>> GetDetailBanner(BannerGetDetail_RequestData requestData);
        Task<DataResponsive<BannerInsert_ResponseData>> InsertBanner(BannerInsert_RequestData requestData);
        Task<DataResponsive> UpdateBanner(BannerUpdate_RequestData requestData);
        Task<DataResponsive> DeleteBanner(BannerDelete_RequestData requestData);
        Task<DataResponsive> ToggleBannerStatus(BannerToggleStatus_RequestData requestData);
        Task<DataResponsive<BannerCategoryList_ResponseData>> GetBannerCategories(BannerCategoryList_RequestData requestData);
        Task<DataResponsive> ToggleBannerCategoryStatus(BannerCategoryAction_RequestData requestData);
        Task<DataResponsive> DeleteBannerCategory(BannerCategoryAction_RequestData requestData);
        Task<DataResponsive<BannerBatchSave_ResponseData>> BatchSaveBanners(BannerBatchSave_RequestData requestData);
    }
}
