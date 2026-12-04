using Microsoft.AspNetCore.Http;

namespace APIClient.TicketAPIs.HomePage.Models
{
    public sealed class CareerApplicationRequest
    {
        public int ArticleID { get; set; }
        public string FullName { get; set; } = "";
        public string PhoneNumber { get; set; } = "";
        public string Email { get; set; } = "";
        public IFormFile CvFile { get; set; } = null!;
        public string? IpAddress { get; set; }
    }

    public sealed class CareerApplicationResponse
    {
        public long SubmissionId { get; set; }
        public string AppliedPosition { get; set; } = "";
    }
}
