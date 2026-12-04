using System;

namespace DataAccess.Ticket.DTO
{
    public class ContactSubmissionGetListRequest
    {
        public string Keyword { get; set; } = string.Empty;
        public string FormType { get; set; } = "ALL";
        public string Status { get; set; } = "ALL";
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class ContactSubmissionUpdateStatusRequest
    {
        public long SubmissionId { get; set; }
        public string Status { get; set; } = string.Empty;
        public string AdminNote { get; set; } = string.Empty;
        public string UpdatedBy { get; set; } = string.Empty;
    }

    public class ContactSubmissionDeleteRequest
    {
        public long SubmissionId { get; set; }
        public string DeletedBy { get; set; } = string.Empty;
    }
}
