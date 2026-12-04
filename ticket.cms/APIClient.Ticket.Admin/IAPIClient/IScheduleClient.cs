using APIClient.Ticket.Admin.Models;
using Lib.Utils;

namespace APIClient.Ticket.Admin.APIClient
{
    public interface IScheduleClient
    {
        Task<DataResponsive> CancelSchedule(ClientRequest.TicketAPIsAdmin.ScheduleCancel requestData);
        Task<DataResponsive> ChangeStatus(ClientRequest.TicketAPIsAdmin.ScheduleChangeStatus requestData);
        Task<DataResponsive> DeleteSchedule(ClientRequest.TicketAPIsAdmin.ScheduleDelete requestData);
        Task<ClientResponse.TicketAPIsAdmin.ScheduleGetPriceHistory> GetPriceHistory(ClientRequest.TicketAPIsAdmin.ScheduleGetPriceHistory requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetById>> GetScheduleById(ClientRequest.TicketAPIsAdmin.ScheduleGetById requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetCalendar>> GetScheduleCalendar(ClientRequest.TicketAPIsAdmin.ScheduleGetCalendar requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetList>> GetScheduleList(ClientRequest.TicketAPIsAdmin.ScheduleGetList requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleInsert>> InsertSchedule(ClientRequest.TicketAPIsAdmin.ScheduleInsert requestData);
        Task<DataResponsive> LockSeats(ClientRequest.TicketAPIsAdmin.ScheduleLockSeats requestData);
        Task<DataResponsive> SetPrice(ClientRequest.TicketAPIsAdmin.ScheduleSetPrice requestData);
        Task<DataResponsive> UpdateSchedule(ClientRequest.TicketAPIsAdmin.ScheduleUpdate requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetSeatMapJson>> GetSeatMapJson(ClientRequest.TicketAPIsAdmin.ScheduleGetSeatMapJson requestData);
        Task<DataResponsive<ClientResponse.TicketAPIsAdmin.ScheduleGetItemsForSale>> GetItemsForSaleBySchedule(ClientRequest.TicketAPIsAdmin.ScheduleGetItemsForSale requestData);
    }
}
