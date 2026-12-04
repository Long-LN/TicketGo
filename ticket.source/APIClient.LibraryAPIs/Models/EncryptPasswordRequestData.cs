using System;
using System.Collections.Generic;
using System.Text;

namespace APIClient.LibraryAPIs.Models
{
    public partial class ClientRequest
    {
        public partial class LibraryAPIs
        {
            public class EncryptPassword
            {
                public string ServiceName { get; set; }
                public string UserName { get; set; }
                /// <summary>
                /// Password đã md5
                /// </summary>
                public string Password { get; set; }
            }
        }
    }
}
