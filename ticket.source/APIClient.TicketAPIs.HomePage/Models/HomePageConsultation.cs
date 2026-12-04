namespace APIClient.TicketAPIs.HomePage.Models
{
    public partial class ClientRequest
    {
        public partial class CircusAPIs
        {
            public class HomePageSubmitConsultation
            {
                public string FullName { get; set; } = "";
                public string PhoneNumber { get; set; } = "";
                public string? Email { get; set; }
                public string? InterestedProject { get; set; }
                public string? IpAddress { get; set; }
            }
        }
    }

    public partial class ClientResponse
    {
        public partial class CircusAPIs
        {
            public class HomePageConsultationModel
            {
                public long SubmissionId { get; set; }
            }
        }
    }
}
