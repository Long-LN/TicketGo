using System;
using System.ComponentModel.DataAnnotations;
using Lib.Utils.Models;

namespace Model.Admin
{
    public class ContactSubmissionGetList_RequestData : RequestData
    {
        public string? Keyword { get; set; }
        public string? FormType { get; set; } = "ALL";
        public string? Status { get; set; } = "ALL";
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class ContactSubmissionUpdateStatus_RequestData : RequestData
    {
        public long SubmissionId { get; set; }

        [Required]
        public string Status { get; set; } = string.Empty;
        
        public string? AdminNote { get; set; }
        
        public string? UpdatedBy { get; set; }
    }

    public class ContactSubmissionDelete_RequestData : RequestData
    {
        public long SubmissionId { get; set; }
        public string? DeletedBy { get; set; }
    }
}
