using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils.Models;

namespace WEB.Ticket.Models
{
    public sealed class NewsIndexViewModel
    {
        public PagingResponse<HomeNewsViewModel> Articles { get; set; } = new();
        public List<HomeNewsViewModel> MostViewedNews { get; set; } = [];
        public List<string> SubTags { get; set; } = [];
        public string? SubTag { get; set; }
        public int? CategoryID { get; set; }
        public bool ArticlesAvailable { get; set; }
        public bool MostViewedNewsAvailable { get; set; }
        public bool SubTagsAvailable { get; set; }
    }

    public sealed class NewsDetailViewModel
    {
        public bool IsNotFound { get; set; }
        public ClientResponse.CircusAPIs.HomePageNewsDetailModel? Article { get; set; }
        public string ContentHtml { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public string? SeoImageUrl { get; set; }
        public ClientResponse.CircusAPIs.HomePageNewsNextPrevModel? PreviousArticle { get; set; }
        public ClientResponse.CircusAPIs.HomePageNewsNextPrevModel? NextArticle { get; set; }
    }
}
