using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils.Models;

namespace WEB.Ticket.Models
{
    public sealed class ShowIndexViewModel
    {
        public PagingResponse<HomeShowViewModel> Shows { get; set; } = new();
        public List<ClientResponse.CircusAPIs.HomePageShowCategoryModel> Categories { get; set; } = [];
        public List<ClientResponse.CircusAPIs.HomePageLocationDropdownModel> Locations { get; set; } = [];
        public List<ClientResponse.CircusAPIs.HomePageVenueDropdownModel> Venues { get; set; } = [];
        public string? Keyword { get; set; }
        public int? CategoryID { get; set; }
        public int? Venue { get; set; }
        public int? City { get; set; }
        public string? FromDate { get; set; }
        public string? ToDate { get; set; }
        public bool ShowsAvailable { get; set; }
    }

    public sealed class ShowDetailViewModel
    {
        public bool IsNotFound { get; set; }
        public ClientResponse.CircusAPIs.HomePageShowDetailModel? Show { get; set; }
        public string DescriptionHtml { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public string? AvatarImageUrl { get; set; }
        public string? TrailerUrl { get; set; }
        public List<string> GalleryImages { get; set; } = [];
    }
}
