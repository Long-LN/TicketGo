using System;
using System.Collections.Generic;
using System.Text;

namespace APIClient.Ticket.CDN.Models
{
    public partial class ClientResponse
    {
        public partial class TicketAPIsCDN
        {
            public class ObjectItemModel
            {
                public string ObjectName { get; set; } = null!;
                public string Url { get; set; } = null!;
                public ulong Size { get; set; }
                public DateTime? LastModified { get; set; }
                public bool IsDir { get; set; }
            }

            public class ObjectPagedListResponseData
            {
                public List<ObjectItemModel> Items { get; set; } = new List<ObjectItemModel>();
                public int PageIndex { get; set; }
                public int PageSize { get; set; }
                public int TotalCount { get; set; }
                public int TotalPages { get; set; }
            }
        }
    }
}
