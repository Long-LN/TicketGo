using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO
{
    public interface IBannerDAO
    {
        GetBannerListResponse GetBannerList(GetBannerListRequest requestData);
        GetBannerByIdResponse GetBannerById(GetBannerByIdRequest requestData);
        InsertBannerResponse InsertBanner(InsertBannerRequest requestData);
        BaseActionResponse UpdateBanner(UpdateBannerRequest requestData);
        BaseActionResponse DeleteBanner(DeleteBannerRequest requestData);
        BaseActionResponse ToggleBannerStatus(ToggleBannerStatusRequest requestData);
        BannerCategoryListResponse GetBannerCategories(string? keyword, string? status, int pageIndex, int pageSize);
        BaseActionResponse ToggleBannerCategoryStatus(int categoryID, string updatedBy);
        BaseActionResponse DeleteBannerCategory(int categoryID, string updatedBy);
        BannerBatchSaveResponse BatchSaveBanners(string categoryCode, string? categoryStatus, string bannersJson, string updatedBy);
    }
}
