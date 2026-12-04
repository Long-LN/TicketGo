using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO
{
    public interface ITicketDAO
    {
        GetTicketShowDropdownRawResponse GetTicketShowDropdown(GetTicketShowDropdownRequest requestData);
        GetTicketScheduleDropdownRawResponse GetTicketScheduleDropdown(GetTicketScheduleDropdownRequest requestData);
        GetTicketListRawResponse GetTicketList(GetTicketListRequest requestData);
        GetTicketDetailRawResponse GetTicketDetail(GetTicketDetailRequest requestData);
        BaseActionResponse RevokeTicket(RevokeTicketRequest requestData);
        BaseActionResponse RefundFailedTicket(RefundFailedTicketRequest requestData);
        BaseActionResponse CancelOrder(CancelOrderRequest requestData);
    }
}
