using System;
using System.Collections.Generic;
using System.Text;

namespace Services.Common.Models
{
    public class CheckAccessToken_RequestData
    {
        public int UserID { get; set; }
        public string AccessToken { set; get; }
        public string DeviceDetail { set; get; }
    }
}
