namespace APIClient.Ticket.Admin.Models
{
    public partial class ClientRequest
    {
        public partial class TicketAPIsAdmin
        {
            public class ItemGetListAll
            {
                public string Keyword { get; set; }
                public int ItemType { get; set; }
            }
        }
    }
}
