using DataAccess.Ticket.DTO;
using Lib.Utils.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DAO
{
    public interface ISystemManageDAO
    {

        #region Sơ đồ rạp
        BaseActionResponse Hall_UpdateMetadataLocal(int hallId, string hallName, string? note, string? updatedBy);
        List<HallManage> HallManage_GetList(string keyword, int venueId, string status, DateTime? fromDate, DateTime? toDate, int pageIndex, int pageSize, string logID, out int totalRecord, out int code, out string message);
        HallManageDetail? HallManage_GetById(int hallId, string logID, out int code, out string message);
        BaseActionResponse Hall_Save_Wizard(HallSaveWizard_DbReq requestData, string logID, out int newHallId);
        BaseActionResponse Hall_Save_Atomic(HallSaveWizard_DbReq requestData, string logID, out int newHallId);
        BaseActionResponse Hall_GetSavedRequest(string actor, string saveKey, string logID);
        BaseActionResponse HallManage_Insert(HallManageInsert_DbReq requestData, string logID, out int newHallID);
        BaseActionResponse Hall_ImportSeatMap(HallImportSeatMap_DbReq requestData, string logID);
        BaseActionResponse HallManage_Update(HallManageUpdate_DbReq requestData, string logID);
        BaseActionResponse Hall_UpdateSeatCoordinates(HallUpdateSeatCoordinates_DbReq requestData, string logID);
        BaseActionResponse HallManage_ChangeStatus(HallManageChangeStatus_DbReq requestData, string logID);
        BaseActionResponse HallManage_Delete(HallManageDelete_DbReq requestData, string logID);
        List<SeatMapView> Hall_GetSeatMap(int hallId, string logID, out int code, out string message);
        List<HallSeatType> HallSeatType_GetByHall(int hallID, string logID, out int code, out string message);
        #endregion

        #region Quản lý tin tức
        List<NewsManage> News_GetTree(string keyword, string status, int pageIndex, int pageSize, string logID, out int totalRecord);
        List<NewsCategory> NewsCategory_GetList(string? keyword, string? status, int pageIndex, int pageSize, string? logID, out int totalRecord, out int responseCode, out string responseMessage);
        NewsCategoryDetail? NewsCategory_GetById(int categoryID, string? logID, out int totalRecord, out int responseCode, out string responseMessage);
        BaseActionResponse NewsCategory_Insert(NewsCategoryInsert_DbReq requestData, string? logID, out int newCategoryID);
        BaseActionResponse NewsCategory_Update(NewsCategoryUpdate_DbReq requestData, string? logID);
        BaseActionResponse NewsCategory_ToggleStatus(NewsCategoryToggleStatus_DbReq requestData, string? logID);
        BaseActionResponse NewsCategory_Delete(NewsCategoryDelete_DbReq requestData, string? logID);
        NewsArticle? NewsArticle_GetById(int articleID, string logID, out int responseCode, out string responseMessage);
        List<NewsArticleListItem> NewsArticle_GetList(string keyword, int? categoryID, string status, DateTime? fromDate, DateTime? toDate, int pageIndex, int pageSize, string logID, out int totalRecord, out int code, out string message);
        BaseActionResponse NewsArticle_Insert(NewsArticleInsert_DbReq req, string logID, out int newArticleID);
        BaseActionResponse NewsArticle_Update(NewsArticleUpdate_DbReq req, string logID);
        BaseActionResponse NewsArticle_ToggleStatus(int articleID, string? updatedBy, string logID);
        BaseActionResponse NewsArticle_Delete(int articleID, string? deletedBy, string logID);
        #endregion

    }
}
