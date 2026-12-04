using System.Collections.Generic;

namespace APIClient.Ticket.Admin.Models
{
    public partial class ClientResponse
    {
        public partial class TicketAPIsAdmin
        {
            public class CategoryDto
            {
                public int CategoryID { get; set; }
                public string CategoryName { get; set; }
                public string Description { get; set; }
                public int? ShowCount { get; set; }
            }
        }
    }
}
