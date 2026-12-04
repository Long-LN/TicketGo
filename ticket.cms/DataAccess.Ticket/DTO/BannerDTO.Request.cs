namespace DataAccess.Ticket.DTO
{
    public class GetBannerListRequest
    {
        public string? Keyword { get; set; }
        public string? CategoryCode { get; set; }
        public string? BannerType { get; set; }
        public string? Status { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class GetBannerByIdRequest
    {
        public int BannerID { get; set; }
    }

    public class InsertBannerRequest
    {
        public string CategoryCode { get; set; } = string.Empty;
        public string BannerName { get; set; } = string.Empty;

        public string? Title { get; set; }
        public string BannerType { get; set; } = string.Empty;
        public int Position { get; set; }
        public string? ImageUrl { get; set; }
        public string? VideoUrl { get; set; }
        public string? RedirectUrl { get; set; }

        public string? ButtonUrl { get; set; }
        public string? Slogan { get; set; }
        public string? Description { get; set; }
        public string? ButtonText { get; set; }
        public string? BannerShape { get; set; }
        public string? PatternImageUrl { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
    }

    public class UpdateBannerRequest
    {
        public int BannerID { get; set; }
        public string? BannerName { get; set; }

        public string? Title { get; set; }
        public string? BannerType { get; set; }
        public int? Position { get; set; }
        public string? ImageUrl { get; set; }
        public string? VideoUrl { get; set; }
        public string? RedirectUrl { get; set; }

        public string? ButtonUrl { get; set; }
        public string? Slogan { get; set; }
        public string? Description { get; set; }
        public string? ButtonText { get; set; }
        public string? BannerShape { get; set; }
        public string? PatternImageUrl { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;
    }

    public class DeleteBannerRequest
    {
        public int BannerID { get; set; }
        public string DeletedBy { get; set; } = string.Empty;
    }

    public class ToggleBannerStatusRequest
    {
        public int BannerID { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;
    }
}
