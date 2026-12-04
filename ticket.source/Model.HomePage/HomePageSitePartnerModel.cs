namespace Model.HomePage
{
    public class HomePageSitePartnerModel
    {
        public int PartnerID { get; set; }
        public string PartnerName { get; set; } = string.Empty;
        public string? LogoUrl { get; set; }
        public string? WebsiteUrl { get; set; }
        public int DisplayOrder { get; set; }
    }
}
