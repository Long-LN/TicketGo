using System;
using System.Collections.Generic;

namespace DataAccess.Ticket.DTO
{
    public class ContactSubmissionDto
    {
        public long SubmissionId { get; set; }
        public string? CreatedDate { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FormType { get; set; } = string.Empty;
        public string FormTypeDisplay { get; set; } = string.Empty;
        public string ContentDetail { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string StatusDisplay { get; set; } = string.Empty;
        public string AdminNote { get; set; } = string.Empty;
        public string? ContactedAt { get; set; }
        public string ContactedBy { get; set; } = string.Empty;
        public string InterestedProject { get; set; } = string.Empty;
        public string InterestedCourse { get; set; } = string.Empty;
        public string AppliedPosition { get; set; } = string.Empty;
        public string CvFileUrl { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
    }

    public class ContactSubmissionGetListResponse : BaseActionResponse
    {
        public int TotalRecords { get; set; }
        public int TotalPages { get; set; }
        public int TotalPending { get; set; }
        public int TotalContacted { get; set; }
        public List<ContactSubmissionDto> Submissions { get; set; } = new List<ContactSubmissionDto>();
    }

    public class ContactSubmissionGetByIdResponse : BaseActionResponse
    {
        public ContactSubmissionDto Data { get; set; } = new ContactSubmissionDto();
    }
}
