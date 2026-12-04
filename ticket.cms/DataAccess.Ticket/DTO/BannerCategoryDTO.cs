namespace DataAccess.Ticket.DTO
{
    public class BannerCategoryDto
    {
        public int CategoryID { get; set; }
        public string CategoryCode { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string? Icon { get; set; }
        public string? Description { get; set; }
        public string Status { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
    }

    public class BannerCategoryThumbnailDto
    {
        public int BannerID { get; set; }
        public string BannerName { get; set; } = string.Empty;
        public string BannerType { get; set; } = string.Empty;
        public int? Position { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public string? VideoUrl { get; set; }
    }

    public class BannerCategoryListResponse
    {
        public List<BannerCategoryDto> Categories { get; set; } = new();
        public int TotalRecords { get; set; }
    }

    public class BannerBatchSaveResponse : BaseActionResponse
    {
        public int SavedCount { get; set; }
    }
}
