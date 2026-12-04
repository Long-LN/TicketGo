namespace APIClient.Ticket.Admin.Models.ResponseData;

public partial class ClientResponse
{
    public partial class TicketAPIsAdmin
    {
        public sealed class SiteServiceInfo
        {
            public int ServiceId { get; set; }
            public int? Position { get; set; }
            public string? Icon { get; set; }
            public string Title { get; set; } = string.Empty;
            public string? Description { get; set; }
            public string? Content { get; set; }
            public string? DetailContent { get; set; }
            public string? LinkCta { get; set; }
            public string? Hotline { get; set; }
            public string? Zalo { get; set; }
            public bool HasRegister { get; set; }
            public string ActionType { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public DateTime CreatedDate { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public string? UpdatedBy { get; set; }
        }

        public sealed class SiteServiceGetList
        {
            public int TotalRecords { get; set; }
            public List<SiteServiceInfo> Services { get; set; } = new();
        }

        public sealed class SiteServiceGetById
        {
            public SiteServiceInfo? ServiceInfo { get; set; }
        }

        public sealed class SiteServiceInsert
        {
            public int NewServiceId { get; set; }
        }
    }
}
