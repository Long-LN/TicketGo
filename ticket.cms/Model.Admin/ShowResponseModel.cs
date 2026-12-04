using DataAccess.Ticket.DTO;
using System;
using System.Collections.Generic;
using System.Text;

namespace Model.Admin
{
    public class ShowInfo
    {
        public int ShowID { get; set; }
        public string? ShowCode { get; set; }
        public string ShowName { get; set; }
        public string? SubTitle { get; set; }
        public string? Producer { get; set; }
        public string? SuitableVenue { get; set; }
        public string? WorkOrigin { get; set; }
        public string? CoreValuesJson { get; set; }
        public string? RolesJson { get; set; }
        public string? ShowType { get; set; }
        /// <summary>Đối tượng khán giả từ dữ liệu đọc; null khi chưa có thông tin.</summary>
        public string? Audience { get; set; }
        public string ShortDescription { get; set; }
        public string Description { get; set; }
        public string Director { get; set; }
        public string Performers { get; set; }
        public string AvatarUrl { get; set; }
        public string PosterUrl { get; set; }
        public string TrailerUrl { get; set; }
        public string Status { get; set; }
        public DateTime? FirstScheduleTime { get; set; }
        public DateTime? LastScheduleTime { get; set; }
        public DateTime? OpenDate { get; set; }
        public bool IsOnlineSale { get; set; }
        public bool IsOfflineSale { get; set; }
        public DateTime? CreateAt { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? LastModified { get; set; }
        public string ModifiedBy { get; set; }
        public List<int> CategoryIdsJson { get; set; }
        public List<string> GalleryUrlsJson { get; set; }
    }

    public class ShowGenaralInfo
    {
        public int ShowID { get; set; }
        public string? ShowCode { get; set; }
        public string ShowName { get; set; }
        public string? SubTitle { get; set; }
        public string? Producer { get; set; }
        public string? SuitableVenue { get; set; }
        public string? WorkOrigin { get; set; }
        public string? CoreValuesJson { get; set; }
        public string? RolesJson { get; set; }
        public string? ShowType { get; set; }
        /// <summary>Đối tượng khán giả từ dữ liệu đọc; null khi chưa có thông tin.</summary>
        public string? Audience { get; set; }
        public string AvatarUrl { get; set; }
        public int? ScheduleCount { get; set; }
        public int? LifetimeScheduleCount { get; set; }
        public string? PerformanceStatus { get; set; }
        public string Status { get; set; }
        public DateTime? FirstScheduleTime { get; set; }
        public DateTime? LastScheduleTime { get; set; }
        public List<string> CategoryNames { get; set; }
    }
    public class ShowGetList_ResponseData
    {
        public int TotalRecords { get; set; }
        public List<ShowGenaralInfo> Shows { get; set; } = new List<ShowGenaralInfo>();
    }

    public class ShowInsert_ResponseData
    {
        public int NewShowID { get; set; }
    }

    public class ShowGetDetail_ResponseData
    {
        public ShowInfo ShowInfo { get; set; }
    }

    public class ShowGetCategories_ResponseData
    {
        public List<ShowCategoryDto> Categories { get; set; } = new List<ShowCategoryDto>();
    }
}
