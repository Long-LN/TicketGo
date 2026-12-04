using Lib.Utils;
using Model.Admin;
using System;
using System.Collections.Generic;
using System.Text;

namespace Service.Admin.IService
{
    public interface ISystemManageService
    {

        #region Sơ đồ rạp
        DataResponsive HallManage_UpdateMetadataLocal(HallMetadataRequest requestData);
        Task<DataResponsive<HallManage_GetList_ResponseData>> HallManage_GetList(HallManage_GetList_RequestData requestData);
        Task<DataResponsive<HallManage_GetByID_ResponseData>> HallManage_GetById(HallManage_GetById_RequestData requestData);
        Task<DataResponsive<HallManage_Insert_ResponseData>> HallManage_Insert(HallManageInsert_RequestData requestData);
        Task<DataResponsive> Hall_ImportSeatMap(HallImportSeatMap_RequestData requestData);
        Task<DataResponsive> HallManage_Update(HallManageUpdate_RequestData requestData);
        Task<DataResponsive> Hall_UpdateSeatCoordinates(HallUpdateSeatCoordinates_RequestData requestData);
        Task<DataResponsive> HallManage_ChangeStatus(HallManageChangeStatus_RequestData requestData);
        Task<DataResponsive> HallManage_Delete(HallManageDelete_RequestData requestData);
        Task<DataResponsive<HallGetSeatMap_ResponseData>> Hall_GetSeatMap(HallGetSeatMap_RequestData requestData);
        Task<DataResponsive<HallSeatTypeGetByHall_ResponseData>> HallSeatType_GetByHall(HallSeatTypeGetByHall_RequestData requestData);
        #endregion

        #region Quản lý tin tức
        Task<DataResponsive<NewsManage_ResponseData>> News_GetTree(News_GetTree_RequestData requestData);
        Task<DataResponsive<NewsArticle_GetList_ResponseData>> NewsArticle_GetList(NewsArticle_GetList_RequestData requestData);
        Task<DataResponsive<NewsCategory_ResponseData>> NewsCategory_GetList(NewsCategory_GetList_RequestData requestData);
        Task<DataResponsive<NewsCategory_Detail_ResponseData>> NewsCategory_GetById(NewsCategoryGetById_RequestData requestData);
        Task<DataResponsive<NewsCategory_Insert_ResponseData>> NewsCategory_Insert(NewsCategoryInsert_RequestData requestData);
        Task<DataResponsive> NewsCategory_Update(NewsCategoryUpdate_RequestData requestData);
        Task<DataResponsive> NewsCategory_ToggleStatus(NewsCategoryToggleStatus_RequestData requestData);
        Task<DataResponsive> NewsCategory_Delete(NewsCategoryDelete_RequestData requestData);
        Task<DataResponsive<NewsArticle_ResponseData>> NewsArticle_GetById(NewsArticleGetById_RequestData requestData);
        Task<DataResponsive<NewsArticle_Insert_ResponseData>> NewsArticle_Insert(NewsArticleInsert_RequestData requestData);
        Task<DataResponsive> NewsArticle_Update(NewsArticleUpdate_RequestData requestData);
        Task<DataResponsive> NewsArticle_ToggleStatus(NewsArticleToggleStatus_RequestData requestData);
        Task<DataResponsive> NewsArticle_Delete(NewsArticleDelete_RequestData requestData);
        #endregion

    }
}
