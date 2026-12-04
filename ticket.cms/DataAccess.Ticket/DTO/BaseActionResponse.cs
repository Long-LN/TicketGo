using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DTO
{
    public class BaseActionResponse
    {
        public int ResponseCode { get; set; }
        public string ResponseMessage { get; set; } = "";
    }
}
