namespace DataAccess.Ticket.DTO
{
    // Public result set of SP_SiteService_GetAll; no CMS audit or permission fields.
    public class SiteServiceDto
    {
        public int ServiceId { get; set; }
        public int? Position { get; set; }
        public string? Icon { get; set; }
        public string Title { get; set; } = "";
        public string? Description { get; set; }
        public string? Content { get; set; }
        public string? DetailContent { get; set; }
        public string? Hotline { get; set; }
        public string? Zalo { get; set; }
        public bool HasRegister { get; set; }
        public string? LinkCta { get; set; }
        public string? ActionType { get; set; }
    }
}
