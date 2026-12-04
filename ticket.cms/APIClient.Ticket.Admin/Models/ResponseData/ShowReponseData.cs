using System;
using System.Collections.Generic;
using System.Text;

namespace APIClient.Ticket.Admin.Models
{
    public partial class ClientResponse
    {
        public partial class TicketAPIsAdmin
        {
            public class ShowGetList
            {
                public int TotalRecords { get; set; }
                public List<ShowGenaralInfo> Shows { get; set; } = new List<ShowGenaralInfo>();
            }

            public class ShowInsert
            {
                public int NewShowID { get; set; }
            }

            public class ShowGetDetail
            {
                public ShowDto ShowInfo { get; set; }
            }

            public class ShowGetCategories
            {
                public List<ShowCategoryDto> Categories { get; set; } = new List<ShowCategoryDto>();
            }

            public class ShowDto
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
                // TargetAudience from the Show read projection; null remains unavailable.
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
                // TargetAudience from the Show read projection; null remains unavailable.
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

            public class ShowCategoryDto
            {
                public int CategoryID { get; set; }
                public string CategoryName { get; set; }
                public string Description { get; set; }
            }
        }
    }
}
