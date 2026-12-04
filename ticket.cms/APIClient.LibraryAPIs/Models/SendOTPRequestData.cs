namespace APIClient.LibraryAPIs.Models
{
    public partial class ClientRequest
    {
        public partial class LibraryAPIs
        {
            public class SendEmail
            {
                public string template_name { get; set; }
                public string toEmail { get; set; }
                public string manualSubject { get; set; }
                public object variables { get; set; }
            }
        }
    }
}
