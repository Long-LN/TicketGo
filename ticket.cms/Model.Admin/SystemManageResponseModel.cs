using DataAccess.Ticket.DTO;
using Lib.Utils.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Model.Admin
{

    #region Sơ đồ rạp
    public class HallManage_GetList_ResponseData : ResponseData
    {
        public int TotalRecords { get; set; }
        public List<HallManage> HallManages { get; set; } = new List<HallManage>();
    }

    public class HallManage_GetByID_ResponseData : ResponseData
    {
        public HallManageDetail HallManageDetail { get; set; } = new HallManageDetail();
    }

    public class HallManage_Insert_ResponseData : ResponseData
    {
        public int NewHallID { get; set; }
    }

    public class HallGetSeatMap_ResponseData : ResponseData
    {
        public List<SeatMapView> SeatMapViews { get; set; } = new List<SeatMapView>();
    }

    public class HallSeatTypeGetByHall_ResponseData : ResponseData
    {
        public List<HallSeatType> HallSeatTypes { get; set; } = new List<HallSeatType>();
    }
    #endregion

    #region Quản lý tin tức
    public class NewsManage_ResponseData : ResponseData
    {
        public int TotalRecords { get; set; }
        public List<NewsManage> NewsManages { get; set; } = new List<NewsManage>();
    }

    public class NewsArticle_GetList_ResponseData : ResponseData
    {
        public int TotalRecords { get; set; }
        public List<NewsArticleListItem> NewsArticles { get; set; } = new List<NewsArticleListItem>();
    }

    public class NewsCategory_ResponseData : ResponseData
    {
        public int TotalRecords { get; set; }
        public List<NewsCategory> NewsCategories { get; set; } = new List<NewsCategory>();
    }

    public class NewsCategory_Detail_ResponseData : ResponseData
    {
        public int TotalRecords { get; set; }
        public NewsCategoryDetail? NewsCategory { get; set; }
    }

    public class NewsArticle_ResponseData : ResponseData
    {
        public NewsArticle? NewsArticle { get; set; }
    }

    public class NewsCategory_Insert_ResponseData : ResponseData
    {
        public int NewCategoryID { get; set; }
    }

    public class NewsArticle_Insert_ResponseData : ResponseData
    {
        public int NewArticleID { get; set; }
    }
    #endregion

}
