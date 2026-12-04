namespace APIClient.TicketAPIs.HomePage.Models
{
    public partial class ClientRequest
    {
        public partial class CircusAPIs
        {
            public class GlobalSearchRequest
            {
                public string Keyword { get; set; } = "";
                public int LimitPerType { get; set; } = 5;
                public string Type { get; set; } = "ALL";
            }
        }
    }
}
