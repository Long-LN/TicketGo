namespace APIClient.Ticket.Admin.Models.RequestData;

public partial class ClientRequest
{
    public partial class TicketAPIsAdmin
    {
        public sealed class SiteServiceGetList
        {
            public string? Keyword { get; set; }
            public string? ActionType { get; set; }
            public string? Status { get; set; }
            public int PageIndex { get; set; } = 1;
            public int PageSize { get; set; } = 20;
        }

        public sealed class SiteServiceGetById
        {
            public int ServiceId { get; set; }
        }

        public abstract class SiteServiceSave
        {
            public string? Icon { get; set; }
            public string Title { get; set; } = string.Empty;
            public string? Description { get; set; }
            public string? Content { get; set; }
            public string? DetailContent { get; set; }
            public string? LinkCta { get; set; }
            public string? Hotline { get; set; }
            public string? Zalo { get; set; }
            public bool HasRegister { get; set; } = true;
            public string? ActionType { get; set; }
        }

        public sealed class SiteServiceInsert : SiteServiceSave
        {
            public string CreatedBy { get; set; } = string.Empty;
        }

        public sealed class SiteServiceUpdate : SiteServiceSave
        {
            public string UpdatedBy { get; set; } = string.Empty;
            public int ServiceId { get; set; }
        }

        public sealed class SiteServiceDelete
        {
            public string DeletedBy { get; set; } = string.Empty;
            public int ServiceId { get; set; }
        }

        public sealed class SiteServiceReorderItem
        {
            public int ServiceId { get; set; }
            public int Position { get; set; }
        }

        public sealed class SiteServiceBatchReorder
        {
            public string UpdatedBy { get; set; } = string.Empty;
            public List<SiteServiceReorderItem> Items { get; set; } = new();
        }
    }
}
