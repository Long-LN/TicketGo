namespace APIClient.TicketAPIs.HomePage.Models
{
    public partial class ClientRequest
    {
        public partial class CircusAPIs
        {
            public class ServiceSystemListRequest
            {
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 6;
            }

            public class ServiceSystemDetailRequest
            {
                public int ServiceId { get; set; }
            }
        }
    }
}
