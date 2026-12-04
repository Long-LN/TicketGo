using Lib.Utils;
using Model.Admin;

namespace Service.Admin.IService
{
    public interface ITicketService
    {
        Task<DataResponsive> RevokeTicketLocal(TicketRevokeLocal_RequestData requestData);
        Task<DataResponsive<TicketShowDropdown_ResponseData>> GetTicketShowDropdown(TicketShowDropdown_RequestData requestData);
        Task<DataResponsive<TicketScheduleDropdown_ResponseData>> GetTicketScheduleDropdown(TicketScheduleDropdown_RequestData requestData);
        Task<DataResponsive<TicketStatusOptions_ResponseData>> GetTicketStatusOptions(TicketStatusOptions_RequestData requestData);
        Task<DataResponsive<TicketGetList_ResponseData>> GetTicketList(TicketGetList_RequestData requestData);
        Task<DataResponsive<TicketGetDetail_ResponseData>> GetTicketDetail(TicketGetDetail_RequestData requestData);
        Task<DataResponsive<TicketCancel_ResponseData>> CancelTicket(TicketCancel_RequestData requestData);
        Task<DataResponsive<TicketRefundFailed_ResponseData>> RefundFailedTicket(TicketRefundFailed_RequestData requestData);
    }
}
