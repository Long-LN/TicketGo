namespace APIClient.Ticket.Admin.Models.RequestData
{
    public partial class ClientRequest
    {
        public partial class TicketAPIsAdmin
        {
            public class AboutUpdate
            {
                public string ContentHTML { get; set; } = string.Empty;
                public string UpdatedBy { get; set; } = string.Empty;
            }
        }
    }
}
