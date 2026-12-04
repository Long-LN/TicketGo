namespace Model.Admin
{
    public class SponsorGeneralInfo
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

    public class SponsorInfo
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

    public class SponsorGetList_ResponseData
    {
        public int TotalRecords { get; set; }
        public List<SponsorGeneralInfo> Sponsors { get; set; } = new();
    }

    public class SponsorGetDetail_ResponseData
    {
        public SponsorInfo? SponsorInfo { get; set; }
    }

    public class SponsorInsert_ResponseData
    {
        public int NewSponsorID { get; set; }
    }
}
