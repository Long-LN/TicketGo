using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DTO
{
    // Dùng chung cho Assign, Remove, Replace Categories
    public class ShowCategoryRequest
    {
        public int ShowID { get; set; }
        public string CategoryIdsJson { get; set; } // VD: "[1, 3, 5]"
    }

    public class ChangeShowStatusRequest
    {
        public int ShowID { get; set; }
        public string Status { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class DeleteShowRequest
    {
        public int ShowID { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class GetShowByIdRequest
    {
        public int ShowID { get; set; }
    }

    public class GetShowCategoriesRequest
    {
        public int ShowID { get; set; }
    }

    public class GetShowListRequest
    {
        public string Keyword { get; set; }
        public string Status { get; set; }
        public int? CategoryId { get; set; }
        public string? ShowType { get; set; }
        public string? TargetAudience { get; set; }
        // Actual performance-date filter supplied to ShowSchedules-backed GetList.
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class InsertShowRequest
    {
        public string? ShowCode { get; set; }
        public string ShowName { get; set; }
        public string? SubTitle { get; set; }
        public string? Producer { get; set; }
        public string? SuitableVenue { get; set; }
        public string? WorkOrigin { get; set; }
        public string? CoreValuesJson { get; set; }
        public string? RolesJson { get; set; }
        public string? ShowType { get; set; }
        public string ShortDescription { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public string Director { get; set; }
        public string Performers { get; set; }
        public string? TargetAudience { get; set; }
        public string AvatarUrl { get; set; }
        public string PosterUrl { get; set; }
        public string TrailerUrl { get; set; }
        public DateTime? OpenDate { get; set; }
        public string CategoryIdsJson { get; set; }
        public List<string> GalleryUrlsJson { get; set; }
        public string CreatedBy { get; set; }
    }

    public class UpdateShowRequest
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
        public string ShortDescription { get; set; }
        public string Description { get; set; }
        public string Director { get; set; }
        public string Performers { get; set; }
        public string? TargetAudience { get; set; }
        public string AvatarUrl { get; set; }
        public string PosterUrl { get; set; }
        public string TrailerUrl { get; set; }
        public string Status { get; set; }
        public string CategoryIdsJson { get; set; }
        public List<string>? GalleryUrlsJson { get; set; }
        public string ModifiedBy { get; set; }
    }
}
