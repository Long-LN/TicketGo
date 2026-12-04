namespace APIClient.TicketAPIs.HomePage.Models
{
    public partial class ClientRequest
    {
        public partial class CircusAPIs
        {
            public class HomePageGetContent
            {
                public int ShowLimit { get; set; } = 4;
                public int NewsLimit { get; set; } = 3;
                public int? CategoryID { get; set; }
            }
        }
    }
}
