using System.ComponentModel.DataAnnotations;
using Lib.Utils.Models;

namespace Model.Admin
{
    public class ContactGetAll_RequestData : RequestData
    {
    }

    public class ContactUpdate_RequestData : RequestData
    {
        [Required]
        public string ContactType { get; set; } = string.Empty;

        public string Representative { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Fax { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string LinkGMap { get; set; } = string.Empty;

        [Required]
        public string UpdatedBy { get; set; } = string.Empty;
    }
}
