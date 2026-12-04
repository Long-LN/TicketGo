using Lib.Utils;
using System;
using System.Collections.Generic;
using System.Text;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace APIClient.Ticket.Admin.IAPIClient
{
    public interface ISystemManageClient
    {

        #region Sơ đồ rạp
        Task<DataResponsive> HallManage_UpdateMetadataLocal(Models.HallMetadataRequest requestData);
        Task<Response.HallManageGetList> HallManage_GetList(Request.HallManageGetList requestData);
        /// <summary>
        /// Lấy danh sách rạp kèm mã và thông báo kết quả để phân biệt lỗi với danh sách rỗng.
        /// </summary>
        Task<DataResponsive<Response.HallManageGetList>> HallManage_GetListResponse(Request.HallManageGetList requestData);
        Task<Response.HallManageGetByID> HallManage_GetById(Request.HallManageGetByID requestData);
        /// <summary>
        /// Lấy chi tiết rạp kèm mã và thông báo kết quả, không chỉ trả phần dữ liệu.
        /// </summary>
        Task<DataResponsive<Response.HallManageGetByID>> HallManage_GetByIdResponse(Request.HallManageGetByID requestData);
        Task<DataResponsive<Response.HallManageInsert>> HallManage_Insert(Request.HallManageInsert requestData);
        Task<DataResponsive> Hall_ImportSeatMap(Request.HallImportSeatMap requestData);
        Task<DataResponsive> HallManage_Update(Request.HallManageUpdate requestData);
        Task<DataResponsive> Hall_UpdateSeatCoordinates(Request.HallUpdateSeatCoordinates requestData);
        Task<DataResponsive> HallManage_ChangeStatus(Request.HallManageChangeStatus requestData);
        Task<DataResponsive> HallManage_Delete(Request.HallManageDelete requestData);
        Task<Response.HallGetSeatMap> Hall_GetSeatMap(Request.HallGetSeatMap requestData);
        /// <summary>
        /// Lấy sơ đồ ghế kèm mã và thông báo kết quả để phân biệt lỗi với dữ liệu rỗng.
        /// </summary>
        Task<DataResponsive<Response.HallGetSeatMap>> Hall_GetSeatMapResponse(Request.HallGetSeatMap requestData);
        Task<Response.HallSeatTypeGetByHall> HallSeatType_GetByHall(Request.HallSeatTypeGetByHall requestData);
        #endregion

            #region Quản lý tin tức
            Task<Response.NewsGetTree> News_GetTree(Request.NewsGetTree requestData);
        Task<DataResponsive<Response.NewsArticleGetList>> NewsArticle_GetList(Request.NewsArticleGetList requestData);
        Task<DataResponsive<Response.NewsCategoryGetList>> NewsCategory_GetList(Request.NewsCategoryGetList requestData);
        Task<DataResponsive<Response.NewsCategoryGetById>> NewsCategory_GetById(Request.NewsCategoryGetById requestData);
        Task<DataResponsive<Response.NewsCategoryInsert>> NewsCategory_Insert(Request.NewsCategoryInsert requestData);
        Task<DataResponsive> NewsCategory_Update(Request.NewsCategoryUpdate requestData);
        Task<DataResponsive> NewsCategory_ToggleStatus(Request.NewsCategoryToggleStatus requestData);
        Task<DataResponsive> NewsCategory_Delete(Request.NewsCategoryDelete requestData);
        Task<DataResponsive<Response.NewsArticleGetById>> NewsArticle_GetById(Request.NewsArticleGetById requestData);
        Task<DataResponsive<Response.NewsArticleInsert>> NewsArticle_Insert(Request.NewsArticleInsert requestData);
        Task<DataResponsive> NewsArticle_Update(Request.NewsArticleUpdate requestData);
        Task<DataResponsive> NewsArticle_ToggleStatus(Request.NewsArticleToggleStatus requestData);
        Task<DataResponsive> NewsArticle_Delete(Request.NewsArticleDelete requestData);
        #endregion


        #region Quản lý banner
        Task<DataResponsive<Response.BannerGetList>> GetListBanner(Request.BannerGetList requestData);
        Task<DataResponsive<Response.BannerGetDetail>> GetDetailBanner(Request.BannerGetDetail requestData);
        Task<DataResponsive<Response.BannerInsert>> InsertBanner(Request.BannerInsert requestData);
        Task<DataResponsive> UpdateBanner(Request.BannerUpdate requestData);
        Task<DataResponsive> DeleteBanner(Request.BannerDelete requestData);
        Task<DataResponsive> ToggleBannerStatus(Request.BannerToggleStatus requestData);
        Task<DataResponsive<Response.BannerCategoryList>> GetBannerCategories(Request.BannerCategoryList requestData);
        Task<DataResponsive> ToggleBannerCategoryStatus(Request.BannerCategoryAction requestData);
        Task<DataResponsive> DeleteBannerCategory(Request.BannerCategoryAction requestData);
        Task<DataResponsive<Response.BannerBatchSave>> BatchSaveBanners(Request.BannerBatchSave requestData);
        #endregion

        #region Quản lý lĩnh vực hoạt động
        Task<DataResponsive<Response.BusinessSectorGetList>> BusinessSector_GetList(Request.BusinessSectorGetList requestData);
        Task<DataResponsive<Response.BusinessSectorGetById>> BusinessSector_GetById(Request.BusinessSectorGetById requestData);
        Task<DataResponsive<Response.BusinessSectorInsert>> BusinessSector_Insert(Request.BusinessSectorInsert requestData);
        Task<DataResponsive> BusinessSector_Update(Request.BusinessSectorUpdate requestData);
        Task<DataResponsive> BusinessSector_Delete(Request.BusinessSectorDelete requestData);
        #endregion

        #region Quản lý hệ thống dịch vụ
        Task<DataResponsive<Response.SiteServiceGetList>> SiteService_GetList(Request.SiteServiceGetList requestData);
        Task<DataResponsive<Response.SiteServiceGetById>> SiteService_GetById(Request.SiteServiceGetById requestData);
        Task<DataResponsive<Response.SiteServiceInsert>> SiteService_Insert(Request.SiteServiceInsert requestData);
        Task<DataResponsive> SiteService_Update(Request.SiteServiceUpdate requestData);
        Task<DataResponsive> SiteService_Delete(Request.SiteServiceDelete requestData);
        Task<DataResponsive> SiteService_BatchReorder(Request.SiteServiceBatchReorder requestData);
        #endregion

        #region Quản lý bộ máy nhân sự
        Task<Response.StaffGetList> GetListStaff(Request.StaffGetList requestData);
        Task<Response.StaffGetDetail> GetDetailStaff(Request.StaffGetDetail requestData);
        Task<DataResponsive<Response.StaffInsert>> InsertStaff(Request.StaffInsert requestData);
        Task<DataResponsive> UpdateStaff(Request.StaffUpdate requestData);
        Task<DataResponsive> DeleteStaff(Request.StaffDelete requestData);
        #endregion

        #region Quản lý đối tác tài trợ
        Task<Response.SponsorGetList> GetListSponsor(Request.SponsorGetList requestData);
        Task<Response.SponsorGetDetail> GetDetailSponsor(Request.SponsorGetDetail requestData);
        Task<DataResponsive<Response.SponsorInsert>> InsertSponsor(Request.SponsorInsert requestData);
        Task<DataResponsive> UpdateSponsor(Request.SponsorUpdate requestData);
        Task<DataResponsive> DeleteSponsor(Request.SponsorDelete requestData);
        /// <summary>
        /// Gọi APIs.Admin lấy danh sách đối tác; API lỗi thì ném exception để controller ghi log
        /// </summary>
        Task<Response.SitePartnerGetList> GetListSitePartner(Request.SitePartnerGetList requestData);
        /// <summary>
        /// Gọi APIs.Admin lấy chi tiết một đối tác; API lỗi thì ném exception để controller ghi log
        /// </summary>
        Task<Response.SitePartnerGetDetail> GetDetailSitePartner(Request.SitePartnerGetDetail requestData);
        /// <summary>
        /// Gọi APIs.Admin thêm đối tác mới
        /// </summary>
        Task<DataResponsive<Response.SitePartnerInsert>> InsertSitePartner(Request.SitePartnerInsert requestData);
        /// <summary>
        /// Gọi APIs.Admin sửa đối tác
        /// </summary>
        Task<DataResponsive> UpdateSitePartner(Request.SitePartnerUpdate requestData);
        /// <summary>
        /// Gọi APIs.Admin xóa mềm đối tác
        /// </summary>
        Task<DataResponsive> DeleteSitePartner(Request.SitePartnerDelete requestData);
        #endregion

        #region Quản lý năng lực và chứng chỉ
        /// <summary>
        /// Gọi APIs.Admin lấy danh sách năng lực; API lỗi thì ném exception để controller ghi log
        /// </summary>
        Task<Response.CapabilityGetList> GetListCapability(Request.CapabilityGetList requestData);
        /// <summary>
        /// Gọi APIs.Admin lấy chi tiết một năng lực; API lỗi thì ném exception để controller ghi log
        /// </summary>
        Task<Response.CapabilityGetDetail> GetDetailCapability(Request.CapabilityGetDetail requestData);
        /// <summary>
        /// Gọi APIs.Admin thêm năng lực mới
        /// </summary>
        Task<DataResponsive<Response.CapabilityInsert>> InsertCapability(Request.CapabilityInsert requestData);
        /// <summary>
        /// Gọi APIs.Admin sửa năng lực
        /// </summary>
        Task<DataResponsive> UpdateCapability(Request.CapabilityUpdate requestData);
        /// <summary>
        /// Gọi APIs.Admin xóa mềm năng lực
        /// </summary>
        Task<DataResponsive> DeleteCapability(Request.CapabilityDelete requestData);
        #endregion

        #region Thông tin liên hệ
        Task<Response.ContactGetAll> GetAllContact(Request.ContactGetAll requestData);
        Task<DataResponsive> UpdateContact(Request.ContactUpdate requestData);
        
        Task<Response.ContactSubmissionGetListResponse> ContactSubmission_GetList(Request.ContactSubmissionGetList requestData);
        Task<DataResponsive> ContactSubmission_UpdateStatus(Request.ContactSubmissionUpdateStatus requestData);
        Task<DataResponsive> ContactSubmission_Delete(Request.ContactSubmissionDelete requestData);
        #endregion
    }
}
