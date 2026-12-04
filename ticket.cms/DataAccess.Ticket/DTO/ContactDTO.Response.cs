namespace DataAccess.Ticket.DTO
{
    public class ContactDto
    {
        public int ContactID { get; set; }
        public string ContactType { get; set; } = string.Empty;
        public string Representative { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Fax { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string LinkGMap { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;
    }

    public class GetAllContactResponse : BaseActionResponse
    {
        public List<ContactDto> Contacts { get; set; } = new();
    }

    public class HomePageContactDto
    {
        public string Representative { get; set; }
        public string Phone { get; set; }
        public string Fax { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string LinkGMap { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
