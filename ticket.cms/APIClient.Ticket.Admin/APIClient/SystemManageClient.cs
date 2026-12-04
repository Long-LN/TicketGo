using APIClient.Ticket.Admin.IAPIClient;
using Lib.Utils;
using Lib.Utils.Extentions;
using Lib.Utils.InternalAuth;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace APIClient.Ticket.Admin.APIClient
{
    public class SystemManageClient : ISystemManageClient, IApiClient, IHttpClientConfigurable
    {
        private readonly string keyConfigURL = "APIClient:TicketAPIsAdmin";
        private readonly HttpClient httpClient;

        public SystemManageClient(HttpClient httpClient, IConfiguration configuration)
        {
            this.httpClient = httpClient;
            var url = configuration.GetSection(keyConfigURL).Value;
            if (string.IsNullOrEmpty(url))
            {
                throw new InvalidOperationException($"{keyConfigURL}: URL is not configured.");
            }
            this.httpClient.BaseAddress = new Uri(url);
        }

        public void Configure(HttpClient client, IConfiguration configuration)
        {
            var url = configuration.GetSection(keyConfigURL).Value;
            if (string.IsNullOrEmpty(url))
            {
                throw new InvalidOperationException($"{keyConfigURL}: URL is not configured.");
            }
            client.BaseAddress = new Uri(url);
        }


        #region Sơ đồ rạp
        public async Task<DataResponsive> HallManage_UpdateMetadataLocal(Models.HallMetadataRequest requestData)
        {
            return await httpClient.PostAsync<DataResponsive>(requestData, "v1.0/HallManage_UpdateMetadataLocal");
        }

        /// <summary>Trả riêng danh sách; dùng HallManage_GetListResponse khi cần kiểm tra mã lỗi ứng dụng.</summary>
        public async Task<Response.HallManageGetList> HallManage_GetList(Request.HallManageGetList requestData)
        {
            var response = await HallManage_GetListResponse(requestData);
            return response.Data;
        }

        public async Task<DataResponsive<Response.HallManageGetList>> HallManage_GetListResponse(Request.HallManageGetList requestData)
        {
            var endpoint = "v1.0/HallManage_GetList";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.HallManageGetList>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        /// <summary>Trả riêng chi tiết; dùng HallManage_GetByIdResponse khi cần kiểm tra mã lỗi ứng dụng.</summary>
        public async Task<Response.HallManageGetByID> HallManage_GetById(Request.HallManageGetByID requestData)
        {
            var response = await HallManage_GetByIdResponse(requestData);
            return response.Data;
        }

        public async Task<DataResponsive<Response.HallManageGetByID>> HallManage_GetByIdResponse(Request.HallManageGetByID requestData)
        {
            var endpoint = "v1.0/HallManage_GetById";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.HallManageGetByID>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive<Response.HallManageInsert>> HallManage_Insert(Request.HallManageInsert requestData)
        {
            var endpoint = "v1.0/HallManage_Insert";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.HallManageInsert>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> Hall_ImportSeatMap(Request.HallImportSeatMap requestData)
        {
            var endpoint = "v1.0/Hall_ImportSeatMap";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> HallManage_Update(Request.HallManageUpdate requestData)
        {
            var endpoint = "v1.0/HallManage_Update";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> Hall_UpdateSeatCoordinates(Request.HallUpdateSeatCoordinates requestData)
        {
            var endpoint = "v1.0/Hall_UpdateSeatCoordinates";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> HallManage_ChangeStatus(Request.HallManageChangeStatus requestData)
        {
            var endpoint = "v1.0/HallManage_ChangeStatus";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> HallManage_Delete(Request.HallManageDelete requestData)
        {
            var endpoint = "v1.0/HallManage_Delete";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        /// <summary>Trả riêng sơ đồ ghế; dùng Hall_GetSeatMapResponse khi cần kiểm tra mã lỗi ứng dụng.</summary>
        public async Task<Response.HallGetSeatMap> Hall_GetSeatMap(Request.HallGetSeatMap requestData)
        {
            var response = await Hall_GetSeatMapResponse(requestData);
            return response.Data;
        }

        public async Task<DataResponsive<Response.HallGetSeatMap>> Hall_GetSeatMapResponse(Request.HallGetSeatMap requestData)
        {
            var endpoint = "v1.0/Hall_GetSeatMap";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.HallGetSeatMap>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<Response.HallSeatTypeGetByHall> HallSeatType_GetByHall(Request.HallSeatTypeGetByHall requestData)
        {
            var endpoint = "v1.0/HallSeatType_GetByHall";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.HallSeatTypeGetByHall>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }
        #endregion

        #region Quản lý tin tức
        public async Task<Response.NewsGetTree> News_GetTree(Request.NewsGetTree requestData)
        {
            var endpoint = "v1.0/News_GetTree";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.NewsGetTree>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }

        public async Task<DataResponsive<Response.NewsArticleGetList>> NewsArticle_GetList(Request.NewsArticleGetList requestData)
        {
            var endpoint = "v1.0/NewsArticle_GetList";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.NewsArticleGetList>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive<Response.NewsCategoryGetList>> NewsCategory_GetList(Request.NewsCategoryGetList requestData)
        {
            var endpoint = "v1.0/NewsCategory_GetList";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.NewsCategoryGetList>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive<Response.NewsCategoryGetById>> NewsCategory_GetById(Request.NewsCategoryGetById requestData)
        {
            var endpoint = "v1.0/NewsCategory_GetById";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.NewsCategoryGetById>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive<Response.NewsCategoryInsert>> NewsCategory_Insert(Request.NewsCategoryInsert requestData)
        {
            var endpoint = "v1.0/NewsCategory_Insert";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.NewsCategoryInsert>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> NewsCategory_Update(Request.NewsCategoryUpdate requestData)
        {
            var endpoint = "v1.0/NewsCategory_Update";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> NewsCategory_ToggleStatus(Request.NewsCategoryToggleStatus requestData)
        {
            var endpoint = "v1.0/NewsCategory_ToggleStatus";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> NewsCategory_Delete(Request.NewsCategoryDelete requestData)
        {
            var endpoint = "v1.0/NewsCategory_Delete";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive<Response.NewsArticleGetById>> NewsArticle_GetById(Request.NewsArticleGetById requestData)
        {
            var endpoint = "v1.0/NewsArticle_GetById";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.NewsArticleGetById>>(requestData, endpoint);
            return responseData;
        }

        public Task<DataResponsive<Response.NewsArticleInsert>> NewsArticle_Insert(Request.NewsArticleInsert requestData)
        {
            return httpClient.PostAsync<DataResponsive<Response.NewsArticleInsert>>(requestData, "v1.0/NewsArticle_Insert");
        }

        public Task<DataResponsive> NewsArticle_Update(Request.NewsArticleUpdate requestData)
        {
            return httpClient.PostAsync<DataResponsive>(requestData, "v1.0/NewsArticle_Update");
        }

        public Task<DataResponsive> NewsArticle_ToggleStatus(Request.NewsArticleToggleStatus requestData)
        {
            return httpClient.PostAsync<DataResponsive>(requestData, "v1.0/NewsArticle_ToggleStatus");
        }

        public Task<DataResponsive> NewsArticle_Delete(Request.NewsArticleDelete requestData)
        {
            return httpClient.PostAsync<DataResponsive>(requestData, "v1.0/NewsArticle_Delete");
        }
        #endregion


        #region Quản lý banner
        public async Task<DataResponsive<Response.BannerGetList>> GetListBanner(Request.BannerGetList requestData)
        {
            var endpoint = "v1.0/GetListBanner";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.BannerGetList>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive<Response.BannerGetDetail>> GetDetailBanner(Request.BannerGetDetail requestData)
        {
            var endpoint = "v1.0/GetDetailBanner";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.BannerGetDetail>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive<Response.BannerInsert>> InsertBanner(Request.BannerInsert requestData)
        {
            var endpoint = "v1.0/InsertBanner";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.BannerInsert>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> UpdateBanner(Request.BannerUpdate requestData)
        {
            var endpoint = "v1.0/UpdateBanner";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> DeleteBanner(Request.BannerDelete requestData)
        {
            var endpoint = "v1.0/DeleteBanner";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> ToggleBannerStatus(Request.BannerToggleStatus requestData)
        {
            var endpoint = "v1.0/ToggleBannerStatus";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public Task<DataResponsive<Response.BannerCategoryList>> GetBannerCategories(Request.BannerCategoryList requestData)
        {
            return httpClient.PostAsync<DataResponsive<Response.BannerCategoryList>>(
                requestData, "v1.0/GetBannerCategories");
        }

        public Task<DataResponsive> ToggleBannerCategoryStatus(Request.BannerCategoryAction requestData)
        {
            return httpClient.PostAsync<DataResponsive>(requestData, "v1.0/ToggleBannerCategoryStatus");
        }

        public Task<DataResponsive> DeleteBannerCategory(Request.BannerCategoryAction requestData)
        {
            return httpClient.PostAsync<DataResponsive>(requestData, "v1.0/DeleteBannerCategory");
        }

        public Task<DataResponsive<Response.BannerBatchSave>> BatchSaveBanners(Request.BannerBatchSave requestData)
        {
            return httpClient.PostAsync<DataResponsive<Response.BannerBatchSave>>(requestData, "v1.0/BatchSaveBanners");
        }
        #endregion

        #region Quản lý lĩnh vực hoạt động
        public Task<DataResponsive<Response.BusinessSectorGetList>> BusinessSector_GetList(Request.BusinessSectorGetList requestData)
        {
            return httpClient.PostAsync<DataResponsive<Response.BusinessSectorGetList>>(requestData, "v1.0/BusinessSector_GetList");
        }

        public Task<DataResponsive<Response.BusinessSectorGetById>> BusinessSector_GetById(Request.BusinessSectorGetById requestData)
        {
            return httpClient.PostAsync<DataResponsive<Response.BusinessSectorGetById>>(requestData, "v1.0/BusinessSector_GetById");
        }

        public Task<DataResponsive<Response.BusinessSectorInsert>> BusinessSector_Insert(Request.BusinessSectorInsert requestData)
        {
            return httpClient.PostAsync<DataResponsive<Response.BusinessSectorInsert>>(requestData, "v1.0/BusinessSector_Insert");
        }

        public Task<DataResponsive> BusinessSector_Update(Request.BusinessSectorUpdate requestData)
        {
            return httpClient.PostAsync<DataResponsive>(requestData, "v1.0/BusinessSector_Update");
        }

        public Task<DataResponsive> BusinessSector_Delete(Request.BusinessSectorDelete requestData)
        {
            return httpClient.PostAsync<DataResponsive>(requestData, "v1.0/BusinessSector_Delete");
        }
        #endregion

        #region Quản lý hệ thống dịch vụ
        public Task<DataResponsive<Response.SiteServiceGetList>> SiteService_GetList(Request.SiteServiceGetList requestData)
        {
            return httpClient.PostAsync<DataResponsive<Response.SiteServiceGetList>>(requestData, "v1.0/SiteService_GetList");
        }

        public Task<DataResponsive<Response.SiteServiceGetById>> SiteService_GetById(Request.SiteServiceGetById requestData)
        {
            return httpClient.PostAsync<DataResponsive<Response.SiteServiceGetById>>(requestData, "v1.0/SiteService_GetById");
        }

        public Task<DataResponsive<Response.SiteServiceInsert>> SiteService_Insert(Request.SiteServiceInsert requestData)
        {
            return httpClient.PostAsync<DataResponsive<Response.SiteServiceInsert>>(requestData, "v1.0/SiteService_Insert");
        }

        public Task<DataResponsive> SiteService_Update(Request.SiteServiceUpdate requestData)
        {
            return httpClient.PostAsync<DataResponsive>(requestData, "v1.0/SiteService_Update");
        }

        public Task<DataResponsive> SiteService_Delete(Request.SiteServiceDelete requestData)
        {
            return httpClient.PostAsync<DataResponsive>(requestData, "v1.0/SiteService_Delete");
        }

        public Task<DataResponsive> SiteService_BatchReorder(Request.SiteServiceBatchReorder requestData)
        {
            return httpClient.PostAsync<DataResponsive>(requestData, "v1.0/SiteService_BatchReorder");
        }
        #endregion

        #region Quản lý bộ máy nhân sự
        public async Task<Response.StaffGetList> GetListStaff(Request.StaffGetList requestData)
        {
            var endpoint = "v1.0/GetListStaff";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.StaffGetList>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }

        public async Task<Response.StaffGetDetail> GetDetailStaff(Request.StaffGetDetail requestData)
        {
            var endpoint = "v1.0/GetDetailStaff";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.StaffGetDetail>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }

        public async Task<DataResponsive<Response.StaffInsert>> InsertStaff(Request.StaffInsert requestData)
        {
            var endpoint = "v1.0/InsertStaff";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.StaffInsert>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> UpdateStaff(Request.StaffUpdate requestData)
        {
            var endpoint = "v1.0/UpdateStaff";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> DeleteStaff(Request.StaffDelete requestData)
        {
            var endpoint = "v1.0/DeleteStaff";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }
        #endregion

        #region Quản lý đối tác tài trợ
        public async Task<Response.SponsorGetList> GetListSponsor(Request.SponsorGetList requestData)
        {
            var endpoint = "v1.0/GetListSponsor";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.SponsorGetList>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }

        public async Task<Response.SponsorGetDetail> GetDetailSponsor(Request.SponsorGetDetail requestData)
        {
            var endpoint = "v1.0/GetDetailSponsor";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.SponsorGetDetail>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }

        public async Task<DataResponsive<Response.SponsorInsert>> InsertSponsor(Request.SponsorInsert requestData)
        {
            var endpoint = "v1.0/InsertSponsor";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.SponsorInsert>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> UpdateSponsor(Request.SponsorUpdate requestData)
        {
            var endpoint = "v1.0/UpdateSponsor";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> DeleteSponsor(Request.SponsorDelete requestData)
        {
            var endpoint = "v1.0/DeleteSponsor";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }
        #endregion

        #region Quản lý đối tác tiêu biểu
        /// <summary>
        /// Gọi APIs.Admin lấy danh sách đối tác; API lỗi thì ném exception để controller ghi log
        /// </summary>
        public async Task<Response.SitePartnerGetList> GetListSitePartner(Request.SitePartnerGetList requestData)
        {
            var endpoint = "v1.0/GetListSitePartner";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.SitePartnerGetList>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }

        /// <summary>
        /// Gọi APIs.Admin lấy chi tiết một đối tác; API lỗi thì ném exception để controller ghi log
        /// </summary>
        public async Task<Response.SitePartnerGetDetail> GetDetailSitePartner(Request.SitePartnerGetDetail requestData)
        {
            var endpoint = "v1.0/GetDetailSitePartner";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.SitePartnerGetDetail>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }

        /// <summary>
        /// Gọi APIs.Admin thêm đối tác mới
        /// </summary>
        public async Task<DataResponsive<Response.SitePartnerInsert>> InsertSitePartner(Request.SitePartnerInsert requestData)
        {
            var endpoint = "v1.0/InsertSitePartner";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.SitePartnerInsert>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        /// <summary>
        /// Gọi APIs.Admin sửa đối tác
        /// </summary>
        public async Task<DataResponsive> UpdateSitePartner(Request.SitePartnerUpdate requestData)
        {
            var endpoint = "v1.0/UpdateSitePartner";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        /// <summary>
        /// Gọi APIs.Admin xóa mềm đối tác
        /// </summary>
        public async Task<DataResponsive> DeleteSitePartner(Request.SitePartnerDelete requestData)
        {
            var endpoint = "v1.0/DeleteSitePartner";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }
        #endregion

        #region Quản lý năng lực và chứng chỉ
        /// <summary>
        /// Gọi APIs.Admin lấy danh sách năng lực; API lỗi thì ném exception để controller ghi log
        /// </summary>
        public async Task<Response.CapabilityGetList> GetListCapability(Request.CapabilityGetList requestData)
        {
            var endpoint = "v1.0/GetListCapability";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.CapabilityGetList>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }

        /// <summary>
        /// Gọi APIs.Admin lấy chi tiết một năng lực; API lỗi thì ném exception để controller ghi log
        /// </summary>
        public async Task<Response.CapabilityGetDetail> GetDetailCapability(Request.CapabilityGetDetail requestData)
        {
            var endpoint = "v1.0/GetDetailCapability";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.CapabilityGetDetail>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }

        /// <summary>
        /// Gọi APIs.Admin thêm năng lực mới
        /// </summary>
        public async Task<DataResponsive<Response.CapabilityInsert>> InsertCapability(Request.CapabilityInsert requestData)
        {
            var endpoint = "v1.0/InsertCapability";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.CapabilityInsert>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        /// <summary>
        /// Gọi APIs.Admin sửa năng lực
        /// </summary>
        public async Task<DataResponsive> UpdateCapability(Request.CapabilityUpdate requestData)
        {
            var endpoint = "v1.0/UpdateCapability";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        /// <summary>
        /// Gọi APIs.Admin xóa mềm năng lực
        /// </summary>
        public async Task<DataResponsive> DeleteCapability(Request.CapabilityDelete requestData)
        {
            var endpoint = "v1.0/DeleteCapability";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }
        #endregion

        #region Thông tin liên hệ
        public async Task<Response.ContactGetAll> GetAllContact(Request.ContactGetAll requestData)
        {
            var endpoint = "v1.0/GetAllContact";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.ContactGetAll>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData.Data;
        }

        public async Task<DataResponsive> UpdateContact(Request.ContactUpdate requestData)
        {
            var endpoint = "v1.0/UpdateContact";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }
        public async Task<Response.ContactSubmissionGetListResponse> ContactSubmission_GetList(Request.ContactSubmissionGetList requestData)
        {
            var endpoint = "v1.0/ContactSubmission/list";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<Response.ContactSubmissionGetListResponse>>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData?.Data ?? new Response.ContactSubmissionGetListResponse();
        }

        public async Task<DataResponsive> ContactSubmission_UpdateStatus(Request.ContactSubmissionUpdateStatus requestData)
        {
            var endpoint = "v1.0/ContactSubmission/status";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<DataResponsive> ContactSubmission_Delete(Request.ContactSubmissionDelete requestData)
        {
            var endpoint = "v1.0/ContactSubmission/delete";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }
        #endregion
    }
}
