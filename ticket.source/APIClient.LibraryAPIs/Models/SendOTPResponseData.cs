using System;
using System.Collections.Generic;
using System.Text;

namespace APIClient.LibraryAPIs.Models
{
    public partial class ClientResponse
    {
        public partial class LibraryAPIs
        {
            public class SendMailResponse
            {
                public string error { get; set; }
            }
            public class SMSOTP
            {
                public int ResponseCode { get; set; }
                public string DataInfo { get; set; }
                public int Status { get; set; }
                public string Description { get; set; }
                public string Signature { get; set; }

            }

            public class ZaloOTPSendMessage_ResponseData
            {
                public ZaloOTPSendMessage_ResponseMeta meta { get; set; }
                public ZaloOTPSendMessage_Data data { get; set; }
            }
            public class ZaloOTPSendMessage_ResponseMeta
            {
                public string code { get; set; }
                public string message { get; set; }
            }
            public class ZaloOTPSendMessage_Data
            {
                public string message_id { get; set; }
                public int status { get; set; }
                public int quota_daily { get; set; }
                public int message_sent { get; set; }
            }
            public class ZaloOTPSendMessage_Quota
            {
                public string remainingQuota { get; set; }
                public string dailyQuota { get; set; }
            }
        }
    }
}
