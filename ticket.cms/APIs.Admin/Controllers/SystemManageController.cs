using APIs.Admin.Helpers;
using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Service.Admin.IService;

namespace APIs.Admin.Controllers
{
    [Route("v{version:apiVersion}/[action]")]
    [ApiVersion("1.0")]
    [ValidateModel]
    [ApiController]
    public class SystemManageController : ControllerBase
    {
        private readonly ISystemManageService systemManageService;
        private readonly IBannerService bannerService;
        private readonly IStaffService staffService;
        private readonly ISponsorService sponsorService;
        /// <summary>
        /// Nghiệp vụ đối tác tiêu biểu
        /// </summary>
        private readonly ISitePartnerService sitePartnerService;
        /// <summary>
        /// Nghiệp vụ năng lực và chứng chỉ
        /// </summary>
        private readonly ICapabilityService capabilityService;
        private readonly IContactService contactService;

        public SystemManageController(
            ISystemManageService systemManageService,
            IBannerService bannerService,
            IStaffService staffService,
            ISponsorService sponsorService,
            ISitePartnerService sitePartnerService,
            ICapabilityService capabilityService,
            IContactService contactService)
        {
            this.systemManageService = systemManageService;
            this.bannerService = bannerService;
            this.staffService = staffService;
            this.sponsorService = sponsorService;
            this.sitePartnerService = sitePartnerService;
            this.capabilityService = capabilityService;
            this.contactService = contactService;
        }


        #region Sơ đồ rạp
        [HttpPost]
        public ActionResult<DataResponsive> HallManage_UpdateMetadataLocal(HallMetadataRequest requestData)
        {
            if (Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") != true)
            {
                return NotFound();
            }
            return systemManageService.HallManage_UpdateMetadataLocal(requestData);
        }

        [HttpPost]
        public async Task<DataResponsive<HallManage_GetList_ResponseData>> HallManage_GetList(HallManage_GetList_RequestData requestData)
        {
            var response = await systemManageService.HallManage_GetList(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<HallManage_GetByID_ResponseData>> HallManage_GetById(HallManage_GetById_RequestData requestData)
        {
            var response = await systemManageService.HallManage_GetById(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<HallManage_Insert_ResponseData>> HallManage_Insert(HallManageInsert_RequestData requestData)
        {
            var response = await systemManageService.HallManage_Insert(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> Hall_ImportSeatMap(HallImportSeatMap_RequestData requestData)
        {
            var response = await systemManageService.Hall_ImportSeatMap(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> HallManage_Update(HallManageUpdate_RequestData requestData)
        {
            var response = await systemManageService.HallManage_Update(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> Hall_UpdateSeatCoordinates(HallUpdateSeatCoordinates_RequestData requestData)
        {
            var response = await systemManageService.Hall_UpdateSeatCoordinates(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> HallManage_ChangeStatus(HallManageChangeStatus_RequestData requestData)
        {
            var response = await systemManageService.HallManage_ChangeStatus(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> HallManage_Delete(HallManageDelete_RequestData requestData)
        {
            var response = await systemManageService.HallManage_Delete(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<HallGetSeatMap_ResponseData>> Hall_GetSeatMap(HallGetSeatMap_RequestData requestData)
        {
            var response = await systemManageService.Hall_GetSeatMap(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<HallSeatTypeGetByHall_ResponseData>> HallSeatType_GetByHall(HallSeatTypeGetByHall_RequestData requestData)
        {
            var response = await systemManageService.HallSeatType_GetByHall(requestData);
            return response;
        }
        #endregion

        #region Quản lý tin tức
        [HttpPost]
        public async Task<DataResponsive<NewsManage_ResponseData>> News_GetTree(News_GetTree_RequestData requestData)
        {
            var response = await systemManageService.News_GetTree(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<NewsArticle_GetList_ResponseData>> NewsArticle_GetList(NewsArticle_GetList_RequestData requestData)
        {
            var response = await systemManageService.NewsArticle_GetList(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<NewsCategory_ResponseData>> NewsCategory_GetList(NewsCategory_GetList_RequestData requestData)
        {
            var response = await systemManageService.NewsCategory_GetList(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<NewsCategory_Detail_ResponseData>> NewsCategory_GetById(NewsCategoryGetById_RequestData requestData)
        {
            var response = await systemManageService.NewsCategory_GetById(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<NewsCategory_Insert_ResponseData>> NewsCategory_Insert(NewsCategoryInsert_RequestData requestData)
        {
            var response = await systemManageService.NewsCategory_Insert(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> NewsCategory_Update(NewsCategoryUpdate_RequestData requestData)
        {
            var response = await systemManageService.NewsCategory_Update(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> NewsCategory_ToggleStatus(NewsCategoryToggleStatus_RequestData requestData)
        {
            var response = await systemManageService.NewsCategory_ToggleStatus(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> NewsCategory_Delete(NewsCategoryDelete_RequestData requestData)
        {
            var response = await systemManageService.NewsCategory_Delete(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<NewsArticle_ResponseData>> NewsArticle_GetById(NewsArticleGetById_RequestData requestData)
        {
            var response = await systemManageService.NewsArticle_GetById(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive<NewsArticle_Insert_ResponseData>> NewsArticle_Insert(NewsArticleInsert_RequestData requestData)
        {
            var response = await systemManageService.NewsArticle_Insert(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> NewsArticle_Update(NewsArticleUpdate_RequestData requestData)
        {
            var response = await systemManageService.NewsArticle_Update(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> NewsArticle_ToggleStatus(NewsArticleToggleStatus_RequestData requestData)
        {
            var response = await systemManageService.NewsArticle_ToggleStatus(requestData);
            return response;
        }

        [HttpPost]
        public async Task<DataResponsive> NewsArticle_Delete(NewsArticleDelete_RequestData requestData)
        {
            var response = await systemManageService.NewsArticle_Delete(requestData);
            return response;
        }
        #endregion


        #region Quản lý banner
        [HttpPost]
        public Task<DataResponsive<BannerGetList_ResponseData>> GetListBanner([FromBody] BannerGetList_RequestData requestData)
        {
            return bannerService.GetListBanner(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<BannerGetDetail_ResponseData>> GetDetailBanner([FromBody] BannerGetDetail_RequestData requestData)
        {
            return bannerService.GetDetailBanner(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<BannerInsert_ResponseData>> InsertBanner([FromBody] BannerInsert_RequestData requestData)
        {
            return bannerService.InsertBanner(requestData);
        }

        [HttpPost]
        public Task<DataResponsive> UpdateBanner([FromBody] BannerUpdate_RequestData requestData)
        {
            return bannerService.UpdateBanner(requestData);
        }

        [HttpPost]
        public Task<DataResponsive> DeleteBanner([FromBody] BannerDelete_RequestData requestData)
        {
            return bannerService.DeleteBanner(requestData);
        }

        [HttpPost]
        public Task<DataResponsive> ToggleBannerStatus([FromBody] BannerToggleStatus_RequestData requestData)
        {
            return bannerService.ToggleBannerStatus(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<BannerCategoryList_ResponseData>> GetBannerCategories([FromBody] BannerCategoryList_RequestData requestData)
        {
            return bannerService.GetBannerCategories(requestData);
        }

        [HttpPost]
        public Task<DataResponsive> ToggleBannerCategoryStatus([FromBody] BannerCategoryAction_RequestData requestData)
        {
            return bannerService.ToggleBannerCategoryStatus(requestData);
        }

        [HttpPost]
        public Task<DataResponsive> DeleteBannerCategory([FromBody] BannerCategoryAction_RequestData requestData)
        {
            return bannerService.DeleteBannerCategory(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<BannerBatchSave_ResponseData>> BatchSaveBanners([FromBody] BannerBatchSave_RequestData requestData)
        {
            return bannerService.BatchSaveBanners(requestData);
        }
        #endregion

        #region Quản lý bộ máy nhân sự
        [HttpPost]
        public Task<DataResponsive<StaffGetList_ResponseData>> GetListStaff([FromBody] StaffGetList_RequestData requestData)
        {
            return staffService.GetListStaff(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<StaffGetDetail_ResponseData>> GetDetailStaff([FromBody] StaffGetDetail_RequestData requestData)
        {
            return staffService.GetDetailStaff(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<StaffInsert_ResponseData>> InsertStaff([FromBody] StaffInsert_RequestData requestData)
        {
            return staffService.InsertStaff(requestData);
        }

        [HttpPost]
        public Task<DataResponsive> UpdateStaff([FromBody] StaffUpdate_RequestData requestData)
        {
            return staffService.UpdateStaff(requestData);
        }

        [HttpPost]
        public Task<DataResponsive> DeleteStaff([FromBody] StaffDelete_RequestData requestData)
        {
            return staffService.DeleteStaff(requestData);
        }
        #endregion

        #region Quản lý đối tác tài trợ
        [HttpPost]
        public Task<DataResponsive<SponsorGetList_ResponseData>> GetListSponsor([FromBody] SponsorGetList_RequestData requestData)
        {
            return sponsorService.GetListSponsor(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<SponsorGetDetail_ResponseData>> GetDetailSponsor([FromBody] SponsorGetDetail_RequestData requestData)
        {
            return sponsorService.GetDetailSponsor(requestData);
        }

        [HttpPost]
        public Task<DataResponsive<SponsorInsert_ResponseData>> InsertSponsor([FromBody] SponsorInsert_RequestData requestData)
        {
            return sponsorService.InsertSponsor(requestData);
        }

        [HttpPost]
        public Task<DataResponsive> UpdateSponsor([FromBody] SponsorUpdate_RequestData requestData)
        {
            return sponsorService.UpdateSponsor(requestData);
        }

        [HttpPost]
        public Task<DataResponsive> DeleteSponsor([FromBody] SponsorDelete_RequestData requestData)
        {
            return sponsorService.DeleteSponsor(requestData);
        }
        #endregion

        #region Quản lý đối tác tiêu biểu
        /// <summary>
        /// API lấy danh sách đối tác tiêu biểu có phân trang
        /// </summary>
        [HttpPost]
        public Task<DataResponsive<SitePartnerGetList_ResponseData>> GetListSitePartner([FromBody] SitePartnerGetList_RequestData requestData)
        {
            return sitePartnerService.GetListSitePartner(requestData);
        }

        /// <summary>
        /// API lấy chi tiết một đối tác
        /// </summary>
        [HttpPost]
        public Task<DataResponsive<SitePartnerGetDetail_ResponseData>> GetDetailSitePartner([FromBody] SitePartnerGetDetail_RequestData requestData)
        {
            return sitePartnerService.GetDetailSitePartner(requestData);
        }

        /// <summary>
        /// API thêm đối tác mới
        /// </summary>
        [HttpPost]
        public Task<DataResponsive<SitePartnerInsert_ResponseData>> InsertSitePartner([FromBody] SitePartnerInsert_RequestData requestData)
        {
            return sitePartnerService.InsertSitePartner(requestData);
        }

        /// <summary>
        /// API sửa đối tác
        /// </summary>
        [HttpPost]
        public Task<DataResponsive> UpdateSitePartner([FromBody] SitePartnerUpdate_RequestData requestData)
        {
            return sitePartnerService.UpdateSitePartner(requestData);
        }

        /// <summary>
        /// API xóa mềm đối tác
        /// </summary>
        [HttpPost]
        public Task<DataResponsive> DeleteSitePartner([FromBody] SitePartnerDelete_RequestData requestData)
        {
            return sitePartnerService.DeleteSitePartner(requestData);
        }
        #endregion

        #region Quản lý năng lực và chứng chỉ
        /// <summary>
        /// API lấy danh sách năng lực, chứng chỉ có phân trang
        /// </summary>
        [HttpPost]
        public Task<DataResponsive<CapabilityGetList_ResponseData>> GetListCapability([FromBody] CapabilityGetList_RequestData requestData)
        {
            return capabilityService.GetListCapability(requestData);
        }

        /// <summary>
        /// API lấy chi tiết một năng lực
        /// </summary>
        [HttpPost]
        public Task<DataResponsive<CapabilityGetDetail_ResponseData>> GetDetailCapability([FromBody] CapabilityGetDetail_RequestData requestData)
        {
            return capabilityService.GetDetailCapability(requestData);
        }

        /// <summary>
        /// API thêm năng lực mới
        /// </summary>
        [HttpPost]
        public Task<DataResponsive<CapabilityInsert_ResponseData>> InsertCapability([FromBody] CapabilityInsert_RequestData requestData)
        {
            return capabilityService.InsertCapability(requestData);
        }

        /// <summary>
        /// API sửa năng lực
        /// </summary>
        [HttpPost]
        public Task<DataResponsive> UpdateCapability([FromBody] CapabilityUpdate_RequestData requestData)
        {
            return capabilityService.UpdateCapability(requestData);
        }

        /// <summary>
        /// API xóa mềm năng lực
        /// </summary>
        [HttpPost]
        public Task<DataResponsive> DeleteCapability([FromBody] CapabilityDelete_RequestData requestData)
        {
            return capabilityService.DeleteCapability(requestData);
        }
        #endregion

        #region Thông tin liên hệ
        [HttpPost]
        public Task<DataResponsive<ContactGetAll_ResponseData>> GetAllContact([FromBody] ContactGetAll_RequestData requestData)
        {
            return contactService.GetAllContact(requestData);
        }

        [HttpPost]
        public Task<DataResponsive> UpdateContact([FromBody] ContactUpdate_RequestData requestData)
        {
            return contactService.UpdateContact(requestData);
        }
        #endregion
    }
}
