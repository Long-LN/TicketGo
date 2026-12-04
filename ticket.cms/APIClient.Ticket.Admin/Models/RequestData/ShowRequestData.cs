using System;
using System.Collections.Generic;
using System.Text;

namespace APIClient.Ticket.Admin.Models
{
    public partial class ClientRequest
    {
        public partial class TicketAPIsAdmin
        {
            public class ShowGetList
            {
                public string? Keyword { get; set; } = string.Empty;
                public string Status { get; set; } = string.Empty;
                public int? CategoryId { get; set; }
                public string? ShowType { get; set; }
                public string? Audience { get; set; }
                // Actual performance dates, not editable Show expected dates.
                public DateTime? FromDate { get; set; }
                public DateTime? ToDate { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 10;
            }

            public class ShowInsert
            {
                public string? ShowCode { get; set; }
                public string ShowName { get; set; }
                public string? SubTitle { get; set; }
                public string? Producer { get; set; }
                public string? SuitableVenue { get; set; }
                public string? WorkOrigin { get; set; }
                public string? CoreValuesJson { get; set; }
                public string? RolesJson { get; set; }
                public string ShortDescription { get; set; }
                public string Description { get; set; }
                public string Director { get; set; }
                public string Performers { get; set; }
                public string? Audience { get; set; }
                public string AvatarUrl { get; set; }
                public string PosterUrl { get; set; }
                public string TrailerUrl { get; set; }
                public DateTime? OpenDate { get; set; }
                public List<int> CategoryIdsJson { get; set; }
                public List<string> GalleryUrlsJson { get; set; }
                public string CreatedBy { get; set; }

                public string Status { get; set; }
            }

            public class ShowUpdate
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
                public string ShortDescription { get; set; }
                public string Description { get; set; }
                public string Director { get; set; }
                public string Performers { get; set; }
                public string? Audience { get; set; }
                public string AvatarUrl { get; set; }
                public string PosterUrl { get; set; }
                public string TrailerUrl { get; set; }
                public string Status { get; set; }
                public List<int> CategoryIdsJson { get; set; }
                public List<string>? GalleryUrlsJson { get; set; }
                public string ModifiedBy { get; set; }
            }

            public class ShowDelete
            {
                public int ShowID { get; set; }
                public string ModifiedBy { get; set; }
            }

            public class ShowGetDetail
            {
                public int ShowID { get; set; }
            }

            public class ShowChangeStatus
            {
                public int ShowID { get; set; }
                public string Status { get; set; }
                public string ModifiedBy { get; set; }
            }

            public class ShowGetCategories
            {
                public int ShowID { get; set; }
            }

            public class ShowCategoryAction
            {
                public int ShowID { get; set; }
                public string CategoryIdsJson { get; set; }
            }
        }
    }
}
