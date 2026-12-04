using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

namespace Lib.Utils.Models
{
    public class RequestData
    {
        public string? RequestID { get; set; }
        public string GetRequestID()
        {
            this.RequestID = !string.IsNullOrEmpty(this.RequestID) ? this.RequestID : DateTime.Now.Ticks.ToString();
            return this.RequestID;
        }
        public override string ToString()
        {
            return JsonConvert.SerializeObject(this);
        }
    }
}
