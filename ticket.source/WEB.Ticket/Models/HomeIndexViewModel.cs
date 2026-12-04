namespace WEB.Ticket.Models
{
    public sealed class HomeIndexViewModel
    {
        public IReadOnlyList<BannerSlideModel> Banners { get; set; } = [];
        public bool BannersAvailable { get; set; }
        public List<HomeShowSectionViewModel> ShowSections { get; } = [];
        public List<HomeLocationViewModel> Locations { get; } = [];
        public List<HomeNewsViewModel> News { get; } = [];
        public List<HomeSponsorViewModel> Sponsors { get; } = [];
        public bool CategoriesAvailable { get; set; }
        public bool LocationsAvailable { get; set; }
        public bool NewsAvailable { get; set; }
        public bool SponsorsAvailable { get; set; }
    }

    public sealed record HomeShowSectionViewModel(int CategoryId, string Name,
        IReadOnlyList<HomeShowViewModel> Shows, bool Available);

    public sealed record HomeLocationViewModel(int ProvinceId, string Name);

    public sealed record HomeSponsorViewModel(string Name, string? ImageUrl);

    public sealed class HomeShowViewModel
    {
        public int ShowID { get; init; }
        public required string ShowName { get; init; }
        public string? ImageUrl { get; init; }
        public int? Duration { get; init; }
        public DateTime? NearestScheduleTime { get; init; }
        public string? ListCategoryName { get; init; }
        public string? VenueName { get; init; }
        public string? Director { get; init; }
        public string? TrailerUrl { get; init; }
        public bool IsOpenSale { get; init; }
        public string StatusLabel { get; init; } = "Chưa tải được lịch diễn";
        public string? ShortDescription { get; init; }
        public long? MinPrice { get; init; }
        public string? HallScale { get; init; }
    }

    public sealed class HomeNewsViewModel
    {
        public string? SubTag { get; init; }
        public int ArticleID { get; init; }
        public required string Title { get; init; }
        public string? CategoryName { get; init; }
        public string? CreatedBy { get; init; }
        public string? Description { get; init; }
        public string? ImageUrl { get; init; }
        public DateTime? PublishedAt { get; init; }
    }

}
