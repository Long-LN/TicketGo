namespace DataAccess.Ticket.DTO
{
    public class GlobalSearchRequest
    {
        public string Keyword { get; set; } = "";
        public int LimitPerType { get; set; } = 5;
        public string Type { get; set; } = "ALL";
    }

    public class GlobalSearchItemDto
    {
        public string EntityType { get; set; } = "";
        public string EntityTypeName { get; set; } = "";
        public int EntityId { get; set; }
        public string Title { get; set; } = "";
        public string? SubTitle { get; set; }
        public string? ImageUrl { get; set; }
        public string? DetailUrl { get; set; }
        public string? ExtraInfo { get; set; }
        public string? HighlightText { get; set; }
        public int OrderWeight { get; set; }
    }

    public class GlobalSearchResultDto
    {
        public List<GlobalSearchItemDto> Items { get; set; } = new();
        public int TotalMatches { get; set; }
        public int ResponseCode { get; set; }
        public string ResponseMessage { get; set; } = "";
    }
}
