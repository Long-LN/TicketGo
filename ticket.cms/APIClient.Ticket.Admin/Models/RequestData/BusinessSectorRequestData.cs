namespace APIClient.Ticket.Admin.Models.RequestData;

public partial class ClientRequest
{
    public partial class TicketAPIsAdmin
    {
        public sealed class BusinessSectorGetList
        {
            public string? Keyword { get; set; }
            public string? Status { get; set; }
            public int PageIndex { get; set; } = 1;
            public int PageSize { get; set; } = 20;
        }

        public sealed class BusinessSectorGetById
        {
            public int SectorId { get; set; }
        }

        public abstract class BusinessSectorSave
        {
            public int? Position { get; set; }
            public string? Icon { get; set; }
            public string Title { get; set; } = string.Empty;
            public string? Description { get; set; }
            public string? LinkCta { get; set; }
        }

        public sealed class BusinessSectorInsert : BusinessSectorSave
        {
            public string CreatedBy { get; set; } = string.Empty;
        }

        public sealed class BusinessSectorUpdate : BusinessSectorSave
        {
            public string UpdatedBy { get; set; } = string.Empty;
            public int SectorId { get; set; }
        }

        public sealed class BusinessSectorDelete
        {
            public string DeletedBy { get; set; } = string.Empty;
            public int SectorId { get; set; }
        }

    }
}
