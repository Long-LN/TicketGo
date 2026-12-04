namespace APIClient.TicketAPIs.HomePage.Models
{
    public partial class ClientResponse
    {
        public partial class CircusAPIs
        {
            public class GlobalSearchItemModel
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

            public class GlobalSearchResponseModel
            {
                public List<GlobalSearchItemModel> Items { get; set; } = new();
                public int TotalMatches { get; set; }
            }
        }
    }
}
