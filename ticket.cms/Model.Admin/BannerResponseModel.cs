namespace Model.Admin
{
    public class BannerGeneralInfo
    {
        public int BannerID { get; set; }
        public int CategoryID { get; set; }
        public string CategoryCode { get; set; } = string.Empty;
        public string BannerName { get; set; } = string.Empty;

        public string? Title { get; set; }
        public string BannerType { get; set; } = string.Empty;
        public int Position { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public string? VideoUrl { get; set; }
        public string? RedirectUrl { get; set; }

        public string? ButtonUrl { get; set; }
        public string? Slogan { get; set; }
        public string? Description { get; set; }
        public string? ButtonText { get; set; }
        public string? BannerShape { get; set; }
        public string? PatternImageUrl { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
    }

    public class BannerInfo
    {
        public int BannerID { get; set; }
        public int CategoryID { get; set; }
        public string CategoryCode { get; set; } = string.Empty;
        public string BannerName { get; set; } = string.Empty;

        public string? Title { get; set; }
        public string BannerType { get; set; } = string.Empty;
        public int Position { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public string? VideoUrl { get; set; }
        public string? RedirectUrl { get; set; }

        public string? ButtonUrl { get; set; }
        public string? Slogan { get; set; }
        public string? Description { get; set; }
        public string? ButtonText { get; set; }
        public string? BannerShape { get; set; }
        public string? PatternImageUrl { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
    }

    public class BannerGetList_ResponseData
    {
        public int TotalRecords { get; set; }
        public List<BannerGeneralInfo> Banners { get; set; } = new();
    }

    public class BannerGetDetail_ResponseData
    {
        public BannerInfo? BannerInfo { get; set; }
    }

    public class BannerInsert_ResponseData
    {
        public int NewBannerID { get; set; }
    }
}
