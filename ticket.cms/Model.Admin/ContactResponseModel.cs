namespace Model.Admin
{
    public class ContactInfo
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

    public class ContactGetAll_ResponseData
    {
        public int TotalRecords { get; set; }
        public List<ContactInfo> Contacts { get; set; } = new();
    }
}
