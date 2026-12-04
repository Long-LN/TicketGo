namespace DataAccess.Ticket.DTO
{
    public class SponsorDto
    {
        public int SponsorID { get; set; }
        public string SponsorName { get; set; } = string.Empty;
        public string? LogoUrl { get; set; }
        public int DisplayOrder { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
    }

    public class GetSponsorListResponse : BaseActionResponse
    {
        public int TotalRecords { get; set; }
        public List<SponsorDto> Sponsors { get; set; } = new();
    }

    public class GetSponsorByIdResponse : BaseActionResponse
    {
        public int TotalRecords { get; set; }
        public SponsorDto? SponsorInfo { get; set; }
    }

    public class InsertSponsorResponse : BaseActionResponse
    {
        public int NewSponsorID { get; set; }
    }
}
