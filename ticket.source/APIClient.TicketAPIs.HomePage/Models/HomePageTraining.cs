namespace APIClient.TicketAPIs.HomePage.Models;

public partial class ClientRequest
{
    public partial class CircusAPIs
    {
        public class HomePageSubmitTraining
        {
            public string FullName { get; set; } = "";
            public string PhoneNumber { get; set; } = "";
            public string Email { get; set; } = "";
            public string? InterestedCourse { get; set; }
            public string? Message { get; set; }
        }
    }
}
