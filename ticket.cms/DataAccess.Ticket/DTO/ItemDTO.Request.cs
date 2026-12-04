using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DTO
{
    public class GetItemListAllRequest
    {
        public string Keyword { get; set; }
        public int ItemType { get; set; }
    }
}
