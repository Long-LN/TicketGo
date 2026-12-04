namespace WEB.Ticket.Models
{
    public class GlobalSearchViewModel
    {
        public List<GlobalSearchItemViewModel> Items { get; set; } = new();
        public int TotalMatches { get; set; }
        public bool IsPartial { get; set; }
    }

    public class GlobalSearchItemViewModel
    {
        public string EntityType { get; set; } = "";
        public string EntityTypeName { get; set; } = "";
        public int EntityId { get; set; }
        public string Title { get; set; } = "";
        public string? SubTitle { get; set; }
        public string? HighlightText { get; set; }
        public string ImageUrl { get; set; } = "";
        public string DetailUrl { get; set; } = "";
        public bool OpensNewTab { get; set; }
    }
}
