namespace DataAccess.Ticket.DTO
{
    public class AboutDto
    {
        public int ContentID { get; set; }
        public string ContentHTML { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;
    }

    public class GetAboutResponse : BaseActionResponse
    {
        public AboutDto? AboutInfo { get; set; }
    }
}
