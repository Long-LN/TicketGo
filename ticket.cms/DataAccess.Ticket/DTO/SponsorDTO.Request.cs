namespace DataAccess.Ticket.DTO
{
    public class GetSponsorListRequest
    {
        public string? Status { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }

    public class InsertSponsorRequest
    {
        public string SponsorName { get; set; } = string.Empty;
        public string? LogoUrl { get; set; }
        public int DisplayOrder { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
    }

    public class GetSponsorByIdRequest
    {
        public int SponsorID { get; set; }
    }

    public class UpdateSponsorRequest
    {
        public int SponsorID { get; set; }
        public string? SponsorName { get; set; }
        public string? LogoUrl { get; set; }
        public int DisplayOrder { get; set; }
    }

    public class DeleteSponsorRequest
    {
        public int SponsorID { get; set; }
    }
}
