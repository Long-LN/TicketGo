using System;
using System.Collections.Generic;
using System.Text;

namespace Services.Common.Models
{
    public class RedisObj_AccessToken
    {
        public static string RedisKeyConfig_AccessToken = "RedisKeyConfig_AccessToken";
        public int UserID { get; set; }
        public string AccessToken { set; get; }
        public string DeviceDetail { set; get; }
    }
}
