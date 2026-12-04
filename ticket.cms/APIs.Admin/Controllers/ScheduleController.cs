using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Service.Admin.IService;

namespace APIs.Admin.Controllers
{
    [Route("v{version:apiVersion}/[action]")]
    [ApiVersion("1.0")]
    [ValidateModel]
    [ApiController]
    public class ScheduleController : ControllerBase
    {
        private readonly IScheduleService scheduleService;

        public ScheduleController(IScheduleService scheduleService)
        {
            this.scheduleService = scheduleService;
        }

        [HttpPost]
        public async Task<DataResponsive> CancelSchedule([FromBody] ScheduleCancel_RequestData requestData) => await scheduleService.CancelSchedule(requestData);

        [HttpPost]
        public async Task<DataResponsive> ChangeScheduleStatus([FromBody] ScheduleChangeStatus_RequestData requestData) => await scheduleService.ChangeStatus(requestData);

        [HttpPost]
        public async Task<DataResponsive> DeleteSchedule([FromBody] ScheduleDelete_RequestData requestData) => await scheduleService.DeleteSchedule(requestData);

        [HttpPost]
        public async Task<DataResponsive<ScheduleGetById_ResponseData>> GetScheduleById([FromBody] ScheduleGetById_RequestData requestData) => await scheduleService.GetScheduleById(requestData);

        [HttpPost]
        public async Task<DataResponsive<ScheduleGetCalendar_ResponseData>> GetScheduleCalendar([FromBody] ScheduleGetCalendar_RequestData requestData) => await scheduleService.GetScheduleCalendar(requestData);

        [HttpPost]
        public async Task<DataResponsive<ScheduleGetList_ResponseData>> GetScheduleList([FromBody] ScheduleGetList_RequestData requestData) => await scheduleService.GetScheduleList(requestData);

        [HttpPost]
        public async Task<DataResponsive<ScheduleGetPriceHistory_ResponseData>> GetPriceHistory([FromBody] ScheduleGetPriceHistory_RequestData requestData) => await scheduleService.GetPriceHistory(requestData);

        [HttpPost]
        public async Task<DataResponsive<ScheduleInsert_ResponseData>> InsertSchedule([FromBody] ScheduleInsert_RequestData requestData) => await scheduleService.InsertSchedule(requestData);

        [HttpPost]
        public async Task<DataResponsive> LockSeats([FromBody] ScheduleLockSeats_RequestData requestData) => await scheduleService.LockSeats(requestData);

        [HttpPost]
        public async Task<DataResponsive> SetPrice([FromBody] ScheduleSetPrice_RequestData requestData) => await scheduleService.SetPrice(requestData);

        [HttpPost]
        public async Task<DataResponsive> UpdateSchedule([FromBody] ScheduleUpdate_RequestData requestData) => await scheduleService.UpdateSchedule(requestData);

        [HttpPost]
        public async Task<DataResponsive<ScheduleGetSeatMapJson_ResponseData>> GetSeatMapJson([FromBody] ScheduleGetSeatMapJson_RequestData requestData) => await scheduleService.GetSeatMapJson(requestData);

        [HttpPost]
        public async Task<DataResponsive<ScheduleGetItemsForSale_ResponseData>> GetItemsForSaleBySchedule([FromBody] ScheduleGetItemsForSale_RequestData requestData) => await scheduleService.GetItemsForSaleBySchedule(requestData);
    }
}
