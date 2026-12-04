using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DTO
{
    // Các DTO Models ánh xạ với DB
    public class ShowGenaralDto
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
        public string? TargetAudience { get; set; }
        public string AvatarUrl { get; set; }
        // TEMPORARY_SP_COMPATIBILITY_RESIDUE: obsolete Show fields retained only for the current SP contract.
        public int? Duration { get; set; }
        public int? ScheduleCount { get; set; }
        public int? LifetimeScheduleCount { get; set; }
        public string? PerformanceStatus { get; set; }
        public string Status { get; set; }
        public DateTime? FirstScheduleTime { get; set; }
        public DateTime? LastScheduleTime { get; set; }
        // Schedule-derived compatibility aliases; never editable Show fields.
        public DateTime? ExpectedStartDate { get; set; }
        public DateTime? ExpectedEndDate { get; set; }
        public string CategoryNames { get; set; }
    }

    public class ShowDto
    {
        public string? CategoryIdsJson { get; set; }
        public string? GalleryJson { get; set; }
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
        public string? TargetAudience { get; set; }
        public string ShortDescription { get; set; }
        public string Description { get; set; }
        public string Director { get; set; }
        public string Performers { get; set; }
        public string AvatarUrl { get; set; }
        public string PosterUrl { get; set; }
        public string TrailerUrl { get; set; }
        // TEMPORARY_SP_COMPATIBILITY_RESIDUE: obsolete Show fields retained only for the current SP contract.
        public int? Duration { get; set; }
        public string Status { get; set; }
        public DateTime? FirstScheduleTime { get; set; }
        public DateTime? LastScheduleTime { get; set; }
        public DateTime? OpenDate { get; set; }
        // Schedule-derived compatibility aliases; never editable Show fields.
        public DateTime? ExpectedStartDate { get; set; }
        public DateTime? ExpectedEndDate { get; set; }
        public bool IsOnlineSale { get; set; }
        public bool IsOfflineSale { get; set; }
        public DateTime? CreateAt { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? LastModified { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class ShowCategoryDto
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; }
        public string Description { get; set; }
    }

    // Response chi tiết cho từng hàm
    public class GetShowByIdResponse : BaseActionResponse
    {
        public ShowDto? ShowInfo { get; set; }
    }

    public class GetShowCategoriesResponse : BaseActionResponse
    {
        public List<ShowCategoryDto> Categories { get; set; } = new List<ShowCategoryDto>();
    }

    public class GetShowListResponse : BaseActionResponse
    {
        public int TotalRecords { get; set; }
        public List<ShowGenaralDto> Shows { get; set; } = new List<ShowGenaralDto>();
    }

    public class InsertShowResponse : BaseActionResponse
    {
        public int NewShowID { get; set; }
    }

    public class ShowGalleryInfo
    {
        public int ImageID { get; set; }
        public string ImageUrl { get; set; }
        public int DisplayOrder { get; set; }
    }
}
