namespace DataAccess.Ticket.DTO
{
    public class GetUserListRequest
    {
        public string Keyword { get; set; } = string.Empty;
        public int UserStatus { get; set; } = -99;
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class GetUserByIdRequest
    {
        public int UserId { get; set; }
    }

    public class InsertUserRequest
    {
        public string UserCode { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Fullname { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public DateTime? DoB { get; set; }
        public byte? Gender { get; set; }
        public int? MaxTicketPerOrder { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
    }

    public class UpdateUserRequest
    {
        public int UserId { get; set; }
        public string UserCode { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Fullname { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public DateTime? DoB { get; set; }
        public byte? Gender { get; set; }
        public int? MaxTicketPerOrder { get; set; }
        public string Password { get; set; } = string.Empty;
        public string ModifiedBy { get; set; } = string.Empty;
    }

    public class ChangeUserStatusRequest
    {
        public int UserId { get; set; }
        public int UserStatus { get; set; }
        public string Actor { get; set; } = string.Empty;
    }

    public class DeleteUserRequest
    {
        public int UserId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string DeletedBy { get; set; } = string.Empty;
    }

    public class ResetUserPasswordRequest
    {
        public int UserId { get; set; }
        public string NewPasswordHash { get; set; } = string.Empty;
        public string Actor { get; set; } = string.Empty;
    }

    public class GetUserOrderHistoryRequest
    {
        public int UserId { get; set; }
        public string Status { get; set; } = string.Empty;
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class BatchUpdateUserLimitRequest
    {
        public List<int> UserIds { get; set; } = new List<int>();
        public int? MaxTicketPerOrder { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;
    }
}
