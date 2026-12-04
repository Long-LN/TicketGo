namespace DataAccess.Ticket.DTO
{
    public class GetAllContactRequest
    {
    }

    public class UpdateContactRequest
    {
        public string ContactType { get; set; } = string.Empty;
        public string Representative { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Fax { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string LinkGMap { get; set; } = string.Empty;
        public string UpdatedBy { get; set; } = string.Empty;
    }
}
