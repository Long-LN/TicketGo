using System.ComponentModel.DataAnnotations;
using Lib.Utils.Models;

namespace Model.Admin
{
    public class UserGetList_RequestData : RequestData
    {
        public string Keyword { get; set; } = string.Empty;
        public int UserStatus { get; set; } = -99;
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class UserGetById_RequestData : RequestData
    {
        public int UserId { get; set; }
    }

    public class UserInsert_RequestData : RequestData
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Fullname { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public DateTime? DoB { get; set; }
        [Range(0, 2, ErrorMessage = "Giới tính không hợp lệ.")]
        public byte? Gender { get; set; }
        public int? MaxTicketPerOrder { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
    }

    public class UserUpdate_RequestData : RequestData
    {
        public int UserId { get; set; }
        public string Fullname { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public DateTime? DoB { get; set; }
        [Range(0, 2, ErrorMessage = "Giới tính không hợp lệ.")]
        public byte? Gender { get; set; }
        public int? MaxTicketPerOrder { get; set; }
        public string Password { get; set; } = string.Empty;
        public string ModifiedBy { get; set; } = string.Empty;
    }

    public class UserChangeStatus_RequestData : RequestData
    {
        public int UserId { get; set; }
        public int UserStatus { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;
    }

    public class UserDelete_RequestData : RequestData
    {
        public int UserId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string DeletedBy { get; set; } = string.Empty;
    }

    public class UserResetPassword_RequestData : RequestData
    {
        public int UserId { get; set; }
        public string NewPassword { get; set; } = string.Empty;
        public string UpdatedBy { get; set; } = string.Empty;
    }

    public class UserGetOrderHistory_RequestData : RequestData
    {
        public int UserId { get; set; }
        public string Status { get; set; } = string.Empty;
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class UserBatchUpdateLimit_RequestData : RequestData
    {
        public List<int> UserIds { get; set; } = new();
        public int? MaxTicketPerOrder { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;
    }
}
