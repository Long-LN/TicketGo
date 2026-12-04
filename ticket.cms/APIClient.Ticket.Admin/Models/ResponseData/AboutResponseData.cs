namespace APIClient.Ticket.Admin.Models.ResponseData
{
    public partial class ClientResponse
    {
        public partial class TicketAPIsAdmin
        {
            public class AboutGet
            {
                public AboutInfo? AboutInfo { get; set; }
            }

            public class AboutInfo
            {
                public int ContentID { get; set; }
                public string ContentHTML { get; set; } = string.Empty;
                public DateTime? UpdatedAt { get; set; }
                public string UpdatedBy { get; set; } = string.Empty;
            }
        }
    }
}
