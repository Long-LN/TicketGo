using static APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace CMS.Models
{
    public class BannerCategoryRowViewModel
    {
        public BannerCategoryInfo Category { get; set; } = new();
        public List<BannerGeneralInfo> Previews { get; set; } = new();
        public int ImageCount { get; set; }
        public bool LoadFailed { get; set; }
    }

    public class BannerManageViewModel
    {
        public List<BannerCategoryRowViewModel> Categories { get; set; } = new();
        public bool LoadFailed { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class BannerSnapshot_ResponseData
    {
        public List<BannerGeneralInfo> Banners { get; set; } = new();
        public int TotalRecords { get; set; }
        public string CategoryStatus { get; set; } = string.Empty;
        public string Revision { get; set; } = string.Empty;
    }
}
