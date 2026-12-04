namespace APIClient.Ticket.Admin.Models.ResponseData;

public partial class ClientResponse
{
    public partial class TicketAPIsAdmin
    {
        public sealed class BusinessSectorInfo
        {
            public int SectorId { get; set; }
            public int? Position { get; set; }
            public string? Icon { get; set; }
            public string Title { get; set; } = string.Empty;
            public string? Description { get; set; }
            public string? LinkCta { get; set; }
            public string Status { get; set; } = string.Empty;
            public DateTime CreatedDate { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public string? UpdatedBy { get; set; }
        }

        public sealed class BusinessSectorGetList
        {
            public int TotalRecords { get; set; }
            public List<BusinessSectorInfo> Sectors { get; set; } = new();
        }

        public sealed class BusinessSectorGetById
        {
            public BusinessSectorInfo? SectorInfo { get; set; }
        }

        public sealed class BusinessSectorInsert
        {
            public int NewSectorId { get; set; }
        }
    }
}
