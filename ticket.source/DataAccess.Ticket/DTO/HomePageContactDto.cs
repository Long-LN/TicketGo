using System;

namespace DataAccess.Ticket.DTO
{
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
