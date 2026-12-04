using Lib.Utils.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Model.Admin
{

    #region Sơ đồ rạp
    public class HallManage_GetList_RequestData : RequestData
    {
        public string? Keyword { get; set; }
        public int VenueId { get; set; } = 0;
        public string? Status { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class HallManage_GetById_RequestData : RequestData
    {
        public int HallID { get; set; }
    }

    public class HallManageInsert_RequestData : RequestData
    {
        public string? SaveKey { get; set; }
        public string? CoordinatesJson { get; set; }
        public string? BackgroundHash { get; set; }
        public int Capacity { get; set; }
        public string? Scale { get; set; }
        public string? BackgroundImageUrl { get; set; }
        public int VenueId { get; set; }
        public string HallName { get; set; }
        public int TempHallId { get; set; }
        public string? Note { get; set; }
        public string SeatTypesJson { get; set; }
        public string SeatsJson { get; set; } // Danh sách ghế từ file excel
        public string CreatedBy { get; set; }
    }

    public class HallImportSeatMap_RequestData : RequestData
    {
        public int HallId { get; set; }
        public int? TempHallId { get; set; } = 0;
        public string SeatsJson { get; set; }
        public string Mode { get; set; } = "SAVE";
        public string UpdatedBy { get; set; }
    }

    public class HallManageUpdate_RequestData : RequestData
    {
        public string? SaveKey { get; set; }
        public string? CoordinatesJson { get; set; }
        public string? BackgroundHash { get; set; }
        /// <summary>
        /// JSON ghi các khóa ghế gốc, ghế xóa và bộ ghế thay thế để tránh làm mất ghế ngoài ý muốn.
        /// </summary>
        public string? SeatMapEditIntentJson { get; set; }
        public int Capacity { get; set; }
        public string? Scale { get; set; }
        public string? BackgroundImageUrl { get; set; }
        public int VenueId { get; set; }
        public int HallId { get; set; }
        public int TempHallId { get; set; }
        public string HallName { get; set; }
        public string? Note { get; set; }
        public string SeatTypesJson { get; set; }
        public string SeatsJson { get; set; } // Danh sách ghế từ file excel
        public string UpdatedBy { get; set; }
    }

    public class HallUpdateSeatCoordinates_RequestData : RequestData
    {
        public int HallId { get; set; }
        public string CoordinatesJson { get; set; }
        public string UpdatedBy { get; set; }
    }

    public class HallManageChangeStatus_RequestData : RequestData
    {
        public int HallId { get; set; }
        public string Action { get; set; } // "CLOSE" | "OPEN"
        public string UpdatedBy { get; set; }
    }

    public class HallManageDelete_RequestData : RequestData
    {
        public int HallId { get; set; }
        public string DeletedBy { get; set; }
    }

    public class HallGetSeatMap_RequestData : RequestData
    {
        public int HallId { get; set; }
    }

    public class HallSeatTypeGetByHall_RequestData : RequestData
    {
        public int HallId { get; set; }
    }
    #endregion

    #region Quản lý tin tức
    public class News_GetTree_RequestData : RequestData
    {
        public string? Keyword { get; set; }
        public string? Status { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class NewsArticle_GetList_RequestData : RequestData
    {
        public string? Keyword { get; set; }
        public int? CategoryID { get; set; }
        public string? Status { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class NewsCategory_GetList_RequestData : RequestData
    {
        public string? Keyword { get; set; }
        public string? Status { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }

    public class NewsCategoryGetById_RequestData : RequestData
    {
        public int CategoryID { get; set; }
    }

    public class NewsCategoryInsert_RequestData : RequestData
    {
        public string? CategoryName { get; set; }
        public string? Slug { get; set; }
        public string? SubTags { get; set; }
        public string? Status { get; set; }
        public string? CreatedBy { get; set; }
    }

    public class NewsCategoryUpdate_RequestData : RequestData
    {
        public int CategoryID { get; set; }
        public string? CategoryName { get; set; }
        public string? Slug { get; set; }
        public string? SubTags { get; set; }
        public string? Status { get; set; }
        public string? UpdatedBy { get; set; }
    }

    public class NewsCategoryToggleStatus_RequestData : RequestData
    {
        public int CategoryID { get; set; }
        public string? UpdatedBy { get; set; }
    }

    public class NewsCategoryDelete_RequestData : RequestData
    {
        public int CategoryID { get; set; }
        public string? DeletedBy { get; set; }
    }

    public class NewsArticleGetById_RequestData : RequestData
    {
        public int ArticleID { get; set; }
    }

    public class NewsArticleInsert_RequestData : RequestData
    {
        public string Title { get; set; }
        public string? SubTag { get; set; }
        public string? Description { get; set; }
        public int? CategoryID { get; set; }
        public string? ThumbnailUrl { get; set; }
        public string? ContentHTML { get; set; }
        public DateTime? PublishedAt { get; set; }
        public string? Status { get; set; }
        public string? CreatedBy { get; set; }
        public string? Slug { get; set; }
        public string? SeoTitle { get; set; }
        public string? SeoDescription { get; set; }
        public string? SeoKeyword { get; set; }
        public string? SeoImage { get; set; }
    }

    public class NewsArticleUpdate_RequestData : RequestData
    {
        public int ArticleID { get; set; }
        public string? Title { get; set; }
        public string? SubTag { get; set; }
        public string? Description { get; set; }
        public int? CategoryID { get; set; }
        public string? ThumbnailUrl { get; set; }
        public string? ContentHTML { get; set; }
        public DateTime? PublishedAt { get; set; }
        public string? Status { get; set; }
        public string? Slug { get; set; }
        public string? SeoTitle { get; set; }
        public string? SeoDescription { get; set; }
        public string? SeoKeyword { get; set; }
        public string? SeoImage { get; set; }
        public string? UpdatedBy { get; set; }
    }

    public class NewsArticleToggleStatus_RequestData : RequestData
    {
        public int ArticleID { get; set; }
        public string? UpdatedBy { get; set; }
    }

    public class NewsArticleDelete_RequestData : RequestData
    {
        public int ArticleID { get; set; }
        public string? DeletedBy { get; set; }
    }
    #endregion

}
