using System.ComponentModel.DataAnnotations;

namespace APIClient.Ticket.Admin.Models.RequestData
{
    public partial class ClientRequest
    {
        public partial class TicketAPIsAdmin
        {
            public class UserGetList
            {
                public string Keyword { get; set; } = string.Empty;
                public int UserStatus { get; set; } = -99;
                public DateTime? FromDate { get; set; }
                public DateTime? ToDate { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 20;
            }

            public class UserGetById
            {
                public int UserId { get; set; }
            }

            public class UserInsert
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

            public class UserUpdate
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

            public class UserChangeStatus
            {
                public int UserId { get; set; }
                public int UserStatus { get; set; }
                public string UpdatedBy { get; set; } = string.Empty;
            }

            public class UserDelete
            {
                public int UserId { get; set; }
                public string Reason { get; set; } = string.Empty;
                public string DeletedBy { get; set; } = string.Empty;
            }

            public class UserResetPassword
            {
                public int UserId { get; set; }
                public string NewPassword { get; set; } = string.Empty;
                public string UpdatedBy { get; set; } = string.Empty;
            }

            public class UserGetOrderHistory
            {
                public int UserId { get; set; }
                public string Status { get; set; } = string.Empty;
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 20;
            }

            public class UserBatchUpdateLimit
            {
                public List<int> UserIds { get; set; } = new();
                public int? MaxTicketPerOrder { get; set; }
                public string UpdatedBy { get; set; } = string.Empty;
            }
        }
    }
}
