using DataAccess.Ticket.DTO;

namespace Model.Admin
{
    public class UserGetList_ResponseData
    {
        public int TotalRecords { get; set; }
        public List<UserDto> Users { get; set; } = new();
    }

    public class UserGetById_ResponseData
    {
        public UserDto? UserInfo { get; set; }
        public DataAccess.Ticket.DTO.UserOrderSummaryDto? OrderSummary { get; set; }
        public List<UserOrderHistoryDto> RecentOrders { get; set; } = new();
    }

    public class UserInsert_ResponseData
    {
        public int NewUserId { get; set; }
    }

    public class UserGetOrderHistory_ResponseData
    {
        public int TotalRecords { get; set; }
        public List<UserOrderHistoryDto> Orders { get; set; } = new();
    }
}
