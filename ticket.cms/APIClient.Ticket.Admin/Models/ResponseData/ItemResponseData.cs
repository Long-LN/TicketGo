using System;
using System.Collections.Generic;

namespace APIClient.Ticket.Admin.Models
{
    public partial class ClientResponse
    {
        public partial class TicketAPIsAdmin
        {
            public class ItemDto
            {
                public int ItemID { get; set; }
                public string ItemCode { get; set; }
                public string ItemName { get; set; }
                public int ItemTypeId { get; set; }
                public string ItemTypeName { get; set; }
                public string ItemDescription { get; set; }
                public bool Status { get; set; }
                public DateTime CreatedAt { get; set; }
                public string ModifiedBy { get; set; }
                public long DefaultPrice { get; set; }
                public int? VariantCount { get; set; }
                public int? ComboChildCount { get; set; }
            }

            public class ItemGetListAll
            {
                public int TotalRecords { get; set; }
                public List<ItemDto> Items { get; set; } = new List<ItemDto>();
            }
        }
    }
}
