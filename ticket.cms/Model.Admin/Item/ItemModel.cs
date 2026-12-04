using Lib.Utils;
using System.Collections.Generic;
using DataAccess.Ticket.DTO;

namespace Model.Admin
{
    public class ItemGetListAll_RequestData
    {
        public string? Keyword { get; set; }
        public int ItemType { get; set; }
    }

    public class ItemGetListAll_ResponseData
    {
        public int TotalRecords { get; set; }
        public List<ItemDto> Items { get; set; } = new List<ItemDto>();
    }
}
