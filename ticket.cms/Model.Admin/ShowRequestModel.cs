using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Lib.Utils.Models;

namespace Model.Admin
{
    public class ShowGetList_RequestData : RequestData
    {
        public string? Keyword { get; set; } = string.Empty;
        public string? Status { get; set; } = string.Empty;
        public int? CategoryId { get; set; }
        public string? ShowType { get; set; }
        public string? Audience { get; set; }
        /// <summary>Ngày diễn thực tế sớm nhất để lọc danh sách, không phải ngày dự kiến của show.</summary>
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class ShowInsert_RequestData : RequestData
    {
        public string? ShowCode { get; set; }
        [DisplayName("Tên Show")]
        public string ShowName { get; set; }
        public string? SubTitle { get; set; }
        public string? Producer { get; set; }
        public string? SuitableVenue { get; set; }
        public string? WorkOrigin { get; set; }
        public string? CoreValuesJson { get; set; }
        public string? RolesJson { get; set; }
        public string? ShortDescription { get; set; }
        public string? Description { get; set; }
        public string? Status { get; set; }
        public string? Director { get; set; }
        public string? Performers { get; set; }
        public string? Audience { get; set; }
        [DisplayName("Ảnh đại diện")]
        public string? AvatarUrl { get; set; }
        public string? PosterUrl { get; set; }
        public string? TrailerUrl { get; set; }
        public DateTime? OpenDate { get; set; }
        public List<int>? CategoryIdsJson { get; set; } = new List<int>();
        public List<string>? GalleryUrlsJson { get; set; } = new List<string>();
        public string CreatedBy { get; set; }
    }

    public class ShowUpdate_RequestData : RequestData
    {
        public int ShowID { get; set; }
        public string? ShowCode { get; set; }
        [DisplayName("Tên Show")]
        public string ShowName { get; set; }
        public string? SubTitle { get; set; }
        public string? Producer { get; set; }
        public string? SuitableVenue { get; set; }
        public string? WorkOrigin { get; set; }
        public string? CoreValuesJson { get; set; }
        public string? RolesJson { get; set; }
        public string? ShortDescription { get; set; }
        public string? Description { get; set; }
        public string? Status { get; set; }
        public string? Director { get; set; }
        public string? Performers { get; set; }
        public string? Audience { get; set; }
        [DisplayName("Ảnh đại diện")]
        public string? AvatarUrl { get; set; }
        public string? PosterUrl { get; set; }
        public string? TrailerUrl { get; set; }
        public DateTime? OpenDate { get; set; }
        public List<int>? CategoryIdsJson { get; set; } = new List<int>();
        /// <summary>
        /// Danh sách URL thay thế bộ sưu tập ảnh; null giữ nguyên, danh sách rỗng xóa hết ảnh.
        /// </summary>
        public List<string>? GalleryUrlsJson { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class ShowDelete_RequestData : RequestData
    {
        public int ShowID { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class ShowGetDetail_RequestData : RequestData
    {
        public int ShowID { get; set; }
    }

    public class ShowChangeStatus_RequestData : RequestData
    {
        public int ShowID { get; set; }
        public string? Status { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class ShowGetCategories_RequestData : RequestData
    {
        public int ShowID { get; set; }
    }

    public class ShowCategoryAction_RequestData : RequestData
    {
        public int ShowID { get; set; }
        public string CategoryIdsJson { get; set; }
    }
}
