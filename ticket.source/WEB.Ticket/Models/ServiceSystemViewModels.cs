using Lib.Utils.Models;

namespace WEB.Ticket.Models
{
    public sealed class ServiceSystemIndexViewModel
    {
        public PagingResponse<ServiceSystemViewModel> Services { get; set; } = new();
        public IReadOnlyList<BannerSlideModel> Banners { get; set; } = [];
        public bool ServicesAvailable { get; set; }
    }

    public sealed class ServiceSystemDetailViewModel
    {
        public ServiceSystemViewModel? Service { get; set; }
        public bool IsNotFound { get; set; }
    }

    public sealed class ServiceSystemViewModel
    {
        public int ServiceId { get; init; }
        public string Title { get; init; } = "";
        public string? Description { get; init; }
        public string DescriptionHtml { get; init; } = "";
        public string? Content { get; init; }
        public string? DetailContent { get; init; }
        public string? ImageUrl { get; init; }
        public string? IconClass { get; init; }
        public string? HotlineUrl { get; init; }
        public string? ZaloUrl { get; init; }
        public bool HasRegister { get; init; }
    }
}
