namespace DataAccess.Ticket.DTO;

public sealed class CareerApplicationCreateRequest
{
    public string FullName { get; set; } = "";
    public string PhoneNumber { get; set; } = "";
    public string Email { get; set; } = "";
    public string AppliedPosition { get; set; } = "";
    public string CvFileUrl { get; set; } = "";
    public string? IpAddress { get; set; }
}

public sealed class CareerApplicationCreateResponse : BaseActionResponse
{
    public long SubmissionId { get; set; }
}
