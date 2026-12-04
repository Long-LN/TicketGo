using Lib.Utils;
using Lib.Utils.Models;

namespace APIClient.TicketAPIs.HomePage.Models
{
    public partial class ClientResponse
    {
        public partial class CircusAPIs
        {
            public class SiteServiceModel
            {
                public int ServiceId { get; set; }
                public int? Position { get; set; }
                public string? Icon { get; set; }
                public string Title { get; set; } = "";
                public string? Description { get; set; }
                public string? Content { get; set; }
                public string? DetailContent { get; set; }
                public string? Hotline { get; set; }
                public string? Zalo { get; set; }
                public bool HasRegister { get; set; }
                public string? LinkCta { get; set; }
                public string? ActionType { get; set; }
            }

            public class ServiceSystemContentModel
            {
                public DataResponsive<List<HomePageBannerModel>> Banners { get; set; } = new();
                public DataResponsive<PagingResponse<SiteServiceModel>> Services { get; set; } = new();
                public bool IsPartial { get; set; }
            }
        }
    }
}
