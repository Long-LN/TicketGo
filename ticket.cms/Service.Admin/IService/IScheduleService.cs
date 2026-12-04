using Lib.Utils;
using Model.Admin;

namespace Service.Admin.IService
{
    public interface IScheduleService
    {
        Task<DataResponsive> CancelSchedule(ScheduleCancel_RequestData requestData);
        Task<DataResponsive> ChangeStatus(ScheduleChangeStatus_RequestData requestData);
        Task<DataResponsive> DeleteSchedule(ScheduleDelete_RequestData requestData);
        Task<DataResponsive<ScheduleGetPriceHistory_ResponseData>> GetPriceHistory(ScheduleGetPriceHistory_RequestData requestData);
        Task<DataResponsive<ScheduleGetById_ResponseData>> GetScheduleById(ScheduleGetById_RequestData requestData);
        Task<DataResponsive<ScheduleGetCalendar_ResponseData>> GetScheduleCalendar(ScheduleGetCalendar_RequestData requestData);
        Task<DataResponsive<ScheduleGetList_ResponseData>> GetScheduleList(ScheduleGetList_RequestData requestData);
        Task<DataResponsive<ScheduleInsert_ResponseData>> InsertSchedule(ScheduleInsert_RequestData requestData);
        Task<DataResponsive> LockSeats(ScheduleLockSeats_RequestData requestData);
        Task<DataResponsive> SetPrice(ScheduleSetPrice_RequestData requestData);
        Task<DataResponsive> UnlockSeats(ScheduleUnlockSeats_RequestData requestData);
        Task<DataResponsive> UpdateSchedule(ScheduleUpdate_RequestData requestData);
        Task<DataResponsive<ScheduleGetSeatMapJson_ResponseData>> GetSeatMapJson(ScheduleGetSeatMapJson_RequestData requestData);
        Task<DataResponsive<ScheduleGetItemsForSale_ResponseData>> GetItemsForSaleBySchedule(ScheduleGetItemsForSale_RequestData requestData);
    }
}