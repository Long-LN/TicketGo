namespace DataAccess.Ticket.DTO
{
    public class HomePageSubmitConsultationRequest
    {
        public string FullName { get; set; } = "";
        public string PhoneNumber { get; set; } = "";
        public string? Email { get; set; }
        public string? InterestedProject { get; set; }
        public string? IpAddress { get; set; }
    }

    public class HomePageSubmitConsultationResponse : BaseActionResponse
    {
        public long SubmissionId { get; set; }
    }
}
