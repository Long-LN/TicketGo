using Lib.Utils;

namespace APIClient.TicketAPIs.HomePage.Models
{
    public partial class ClientResponse
    {
        public partial class CircusAPIs
        {
            public class HomePageContentModel
            {
                public DataResponsive<List<HomePageBannerModel>> Banners { get; set; } = new();
                public DataResponsive<List<HomePageShowModel>> Shows { get; set; } = new();
                public Dictionary<int, DataResponsive<HomePageShowDetailModel>> ShowDetails { get; set; } = new();
                public DataResponsive<List<HomePageNewsModel>> News { get; set; } = new();
                public DataResponsive<List<HomePageSitePartnerModel>> Partners { get; set; } = new();
                public bool IsPartial { get; set; }
            }

            public class HomePageSitePartnerModel
            {
                public int PartnerID { get; set; }
                public string PartnerName { get; set; } = string.Empty;
                public string? LogoUrl { get; set; }
                public string? WebsiteUrl { get; set; }
                public int DisplayOrder { get; set; }
            }
        }
    }
}
