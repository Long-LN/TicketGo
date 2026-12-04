namespace APIClient.Ticket.Admin.Models.ResponseData
{
    public partial class ClientResponse
    {
        public partial class TicketAPIsAdmin
        {
            public class UserGetList
            {
                public int TotalRecords { get; set; }
                public List<UserDto> Users { get; set; } = new();
            }

            public class UserOrderSummaryDto
            {
                public int TotalOrders { get; set; }
                public decimal TotalSpent { get; set; }
                public int PaidOrders { get; set; }
                public int RefundedOrders { get; set; }
                public DateTime? LastOrderTime { get; set; }
            }

            public class UserGetById
            {
                public UserDto? UserInfo { get; set; }
                public UserOrderSummaryDto? OrderSummary { get; set; }
                public List<UserOrderHistoryDto> RecentOrders { get; set; } = new();
            }

            public class UserInsert
            {
                public int NewUserId { get; set; }
            }

            public class UserGetOrderHistory
            {
                public int TotalRecords { get; set; }
                public List<UserOrderHistoryDto> Orders { get; set; } = new();
            }

            public class UserDto
            {
                public int UserId { get; set; }
                public string Email { get; set; } = string.Empty;
                public string UserCode { get; set; } = string.Empty;
                public string Phone { get; set; } = string.Empty;
                public string Fullname { get; set; } = string.Empty;
                public DateTime? DoB { get; set; }
                public byte? Gender { get; set; }
                public string GenderName { get; set; } = string.Empty;
                public int? UserStatus { get; set; }
                public bool IsDeleted { get; set; }
                public string StatusCode { get; set; } = string.Empty;
                public string StatusName { get; set; } = string.Empty;
                public int? MaxTicketPerOrder { get; set; }
                public string LimitType { get; set; } = string.Empty;
                public string LimitValue { get; set; } = string.Empty;
                public string LimitBadgeText { get; set; } = string.Empty;
                public int? TotalOrders { get; set; }
                public decimal? TotalSpent { get; set; }

                public DateTime? LastLogin { get; set; }
                public DateTime? CreateAt { get; set; }
            }

            public class UserOrderHistoryDto
            {
                public long OrderID { get; set; }
                public string OrderCode { get; set; } = string.Empty;
                public DateTime? OrderTime { get; set; }
                public decimal? SubtotalAmount { get; set; }
                public decimal? DiscountAmount { get; set; }
                public decimal? TotalAmount { get; set; }
                public string Status { get; set; } = string.Empty;
                public string PaymentCode { get; set; } = string.Empty;
                public string PaymentMethod { get; set; } = string.Empty;
                public int? ScheduleId { get; set; }
                public DateTime? ShowTime { get; set; }
                public DateTime? ScheduleTime { get; set; }
                public int? TicketCount { get; set; }

                public string ShowName { get; set; } = string.Empty;
            }
        }
    }
}
