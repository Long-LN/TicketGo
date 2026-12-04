using System;
using System.Collections.Generic;
using System.Text;

namespace APIClient.LibraryAPIs.Models
{
    public partial class ClientRequest
    {
        public partial class LibraryAPIs
        {
            public class SendOTP
            {
                public string mobile { get; set; }
                public string smsContent { get; set; }
                public string serviceId { get; set; }
                public string brandName { get; set; }
                public string telco { get; set; }
            }

            public class SendEmail
            {
                public string template_name { get; set; }
                public string toEmail { get; set; }
                public string manualSubject { get; set; }
                public object variables { get; set; }
            }

            public class SendZaloOTP
            {
                public string phone { get; set; }
                public string template_id { get; set; }
                public object template_data { get; set; }
            }
        }
    }
}
