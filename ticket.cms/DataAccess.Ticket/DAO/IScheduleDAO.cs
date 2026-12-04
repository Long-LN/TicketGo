using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO
{
    public interface IScheduleDAO
    {
        ScheduleActionResponse CancelSchedule(CancelScheduleRequest requestData);
        ScheduleActionResponse ChangeStatus(ChangeScheduleStatusRequest requestData);
        ScheduleActionResponse DeleteSchedule(DeleteScheduleRequest requestData);
        GetSchedulePriceHistoryResponse GetPriceHistory(GetSchedulePriceHistoryRequest requestData);
        GetScheduleByIdResponse GetScheduleById(GetScheduleByIdRequest requestData);
        GetScheduleCalendarResponse GetScheduleCalendar(GetScheduleCalendarRequest requestData);
        GetScheduleListResponse GetScheduleList(GetScheduleListRequest requestData);
        InsertScheduleResponse InsertSchedule(InsertScheduleRequest requestData);
        ScheduleActionResponse LockSeats(LockSeatsRequest requestData);
        ScheduleActionResponse SetPrice(SetSchedulePriceRequest requestData);
        ScheduleActionResponse UnlockSeats(UnlockSeatsRequest requestData);
        ScheduleActionResponse UpdateSchedule(UpdateScheduleRequest requestData);
        ScheduleActionResponse UpdateScheduleStatus(UpdateScheduleStatusRequest requestData);
        GetSeatMapJsonResponse GetSeatMapJson(GetSeatMapJsonRequest requestData);
        ScheduleActionResponse AutoUpdateStatus();
        GetItemsForSaleByScheduleResponse GetItemsForSaleBySchedule(GetItemsForSaleByScheduleRequest requestData);
        AutoRefundByScheduleResponse AutoRefundBySchedule(AutoRefundByScheduleRequest requestData);
    }
}