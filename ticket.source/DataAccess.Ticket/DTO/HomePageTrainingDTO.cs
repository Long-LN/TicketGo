namespace DataAccess.Ticket.DTO;

public class HomePageSubmitTrainingRequest
{
    public string FullName { get; set; } = "";
    public string PhoneNumber { get; set; } = "";
    public string Email { get; set; } = "";
    public string? InterestedCourse { get; set; }
    public string? Message { get; set; }
    public string? IpAddress { get; set; }
}
