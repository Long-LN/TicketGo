using System;
using System.Collections.Generic;
using System.Text;

namespace APIClient.Ticket.Admin.Models.RequestData
{
    public partial class ClientRequest
    {
        public partial class TicketAPIsAdmin
        {
            public class LocationGetProvince
            {
                public int CountryID { get; set; }
            }

            public class LocationGetWard
            {
                public int ProvinceID { get; set; }
            }
        }
    }
}
