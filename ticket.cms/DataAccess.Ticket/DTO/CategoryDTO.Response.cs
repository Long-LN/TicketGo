using System;
using System.Collections.Generic;

namespace DataAccess.Ticket.DTO
{
    public class CategoryDTO
    {
        public class Response
        {
            public int CategoryID { get; set; }
            public string CategoryName { get; set; }
            public string Description { get; set; }
            public int? ShowCount { get; set; }
        }
    }
}
