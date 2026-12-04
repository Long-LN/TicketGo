using APIClient.Ticket.Admin.APIClient;
using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.Admin.Models;
using APIClient.Ticket.CDN.IAPIClient;
using CMS.Helpers;
using CMS.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class ScheduleController : Controller
    {
        private readonly IScheduleClient scheduleClient;
        private readonly IMediaClient mediaClient;
        private readonly IItemClient itemClient;

        public ScheduleController(IScheduleClient scheduleClient, IMediaClient mediaClient, IItemClient itemClient)
        {
            this.scheduleClient = scheduleClient;
            this.mediaClient = mediaClient;
            this.itemClient = itemClient;
        }

        [AllowPermission("ScheduleManager", UserPermission.IsRead)]
        public IActionResult ScheduleManager()
        {
            return View();
        }

        [AllowPermission("ScheduleManager", UserPermission.IsRead)]
        public async Task<IActionResult> ScheduleGetList(ClientRequest.TicketAPIsAdmin.ScheduleGetList requestData)
        {
            if (!ModelState.IsValid || requestData.FromDate > requestData.ToDate)
            {
                return BadRequest();
            }
            requestData.PageIndex = Math.Max(1, requestData.PageIndex);
            requestData.PageSize = requestData.PageSize <= 0 ? 10 : requestData.PageSize;
            var schedule = await scheduleClient.GetScheduleList(requestData);
            if (schedule.ResponseCode <= 0)
            {
                return StatusCode(StatusCodes.Status502BadGateway, schedule);
            }
            ViewBag.PageIndex = requestData.PageIndex;
            ViewBag.PageSize = requestData.PageSize;
            return PartialView(schedule.Data);
        }

        [AllowPermission("ScheduleManager", UserPermission.IsRead)]
        public async Task<IActionResult> GetCalendarEvents(DateTime? date, int? ShowID, string? Status, int? HallId = null)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }
            var calendarEvents = await scheduleClient.GetScheduleCalendar(new ClientRequest.TicketAPIsAdmin.ScheduleGetCalendar()
            {
                Month = date?.Month ?? DateTime.Now.Month,
                Year = date?.Year ?? DateTime.Now.Year,
                ShowID = ShowID,
                HallId = HallId,
                Status = Status
            });
            if (calendarEvents.ResponseCode <= 0)
            {
                return StatusCode(StatusCodes.Status502BadGateway, calendarEvents);
            }
            var listDaily = calendarEvents.Data.DailySummary ?? new();
            var listFlat = calendarEvents.Data.FlatList ?? new();
            var list = listFlat.Select(e => new
            {
                id = e.ScheduleId,
                title = e.ShowName,
                start = e.StartTime.ToString("s"),
                extendedProps = new
                {
                    showCount = listDaily.FirstOrDefault(d => d.PerformDate.Date == e.StartTime.Date)?.ScheduleCount ?? 0
                }
            }).ToList();
            return Json(list);
        }

        [AllowPermission("ScheduleManager", UserPermission.IsRead)]
        public async Task<IActionResult> ScheduleGetDetail(ClientRequest.TicketAPIsAdmin.ScheduleGetById requestData, [FromQuery] bool Readonly = true)
        {
            var model = new SaveScheduleModel();
            var localOperations = Config.configuration.GetValue<bool>("Ticket:Local:Enabled");
            if (localOperations && requestData.ScheduleId == 0)
            {
                if (!IdentityHelper.Permission.IsInsert)
                {
                    return Forbid();
                }
                model.CheckInTime = null;
            }
            var scheduleRes = await scheduleClient.GetScheduleById(requestData);
            if (localOperations && requestData.ScheduleId > 0 && (scheduleRes?.ResponseCode != 1 || scheduleRes.Data?.ScheduleInfo == null))
            {
                return StatusCode(502, scheduleRes);
            }

            if (scheduleRes != null && scheduleRes.Status)
            {
                var schedule = scheduleRes.Data;
                model.ScheduleId = schedule.ScheduleInfo.ScheduleId;
                model.StatusCode = schedule.ScheduleInfo.Status;
                model.ShowID = schedule.ScheduleInfo.ShowID;
                model.HallId = schedule.ScheduleInfo.HallId;
                model.StartTime = schedule.ScheduleInfo.StartTime;
                model.StartDate = schedule.ScheduleInfo.StartDate;
                model.EndTime = schedule.ScheduleInfo.EndTime ?? DateTime.Now;
                model.OpenSaleTime = schedule.ScheduleInfo.OpenSaleTime ?? DateTime.Now;
                model.CloseSaleTime = schedule.ScheduleInfo.CloseSaleTime ?? DateTime.Now;
                model.CheckInTime = localOperations ? schedule.ScheduleInfo.CheckInTime : schedule.ScheduleInfo.CheckInTime ?? DateTime.Now;
                model.CheckInEndTime = schedule.ScheduleInfo.CheckInEndTime;
                model.Duration = schedule.ScheduleInfo.Duration ?? 0;
                model.ResponsibleStaff = schedule.ScheduleInfo.ResponsibleStaff;
                model.Notes = schedule.ScheduleInfo.Notes;
                model.ReasonBlockSeats = schedule.ScheduleInfo.ReasonBlockSeats;
                model.CanConfigure = schedule.ScheduleInfo.CanConfigure == true;
                model.CanEditMetadata = schedule.ScheduleInfo.CanEditMetadata == true;
                model.CanManageSeats = schedule.ScheduleInfo.CanManageSeats == true;
                var listPriceSet = await scheduleClient.GetPriceHistory(new ClientRequest.TicketAPIsAdmin.ScheduleGetPriceHistory()
                {
                    ScheduleId = model.ScheduleId,
                    LogType = "ALL"
                });
                model.Histories = listPriceSet?.Histories ?? new();

            }

            ViewBag.Readonly = Readonly || (localOperations && requestData.ScheduleId > 0 && (!IdentityHelper.Permission.IsUpdate || !model.CanEditMetadata));

            return PartialView(model);
        }

        [AllowPermission("ScheduleManager", UserPermission.IsRead)]
        public async Task<IActionResult> GetItemsForSaleBySchedule(int scheduleId)
        {
            try
            {
                var resItemsForSale = await scheduleClient.GetItemsForSaleBySchedule(new ClientRequest.TicketAPIsAdmin.ScheduleGetItemsForSale
                {
                    ScheduleId = scheduleId
                });
                if (resItemsForSale == null || resItemsForSale.ResponseCode <= 0 || resItemsForSale.Data == null)
                {
                    return StatusCode(StatusCodes.Status502BadGateway, resItemsForSale);
                }
                return Json(resItemsForSale.Data.Items);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION, "Không tải được dữ liệu giá"));
            }
        }

        [HttpPost]
        [TypeFilter(typeof(ScheduleWritePermissionFilter), Arguments = new object[] { false })]
        public async Task<IActionResult> SaveDataSchedule([FromForm] SaveScheduleModel requestData)
        {
            var localOperations = Config.configuration.GetValue<bool>("Ticket:Local:Enabled");
            if (localOperations && (requestData.ScheduleId > 0 ? !IdentityHelper.Permission.IsUpdate : !IdentityHelper.Permission.IsInsert))
            {
                return Forbid();
            }
            if (localOperations && string.IsNullOrWhiteSpace(Request.Form[nameof(requestData.CheckInTime)]))
            {
                requestData.CheckInTime = null;
            }
            if (!localOperations && (!requestData.CheckInTime.HasValue || !requestData.CheckInEndTime.HasValue))
            {
                ModelState.AddModelError(nameof(requestData.CheckInEndTime), "Vui lòng chọn thời gian check-in");
            }
            if (!ModelState.IsValid)
            {
                return Json(new DataResponsive().returnData(EResponseCode.FAIL, "Thông tin lịch diễn không hợp lệ"));
            }
            requestData.StartTime = requestData.StartDate.Date + requestData.StartTime.TimeOfDay;
            requestData.EndTime = requestData.StartTime.AddMinutes(requestData.Duration);
            if (requestData.ScheduleId > 0)
            {
                var requestDataUpdate = new ClientRequest.TicketAPIsAdmin.ScheduleUpdate
                {
                    ScheduleId = requestData.ScheduleId,
                    ModifiedBy = IdentityHelper.Username,
                    HallId = requestData.HallId,
                    StartTime = requestData.StartTime,
                    EndTime = requestData.EndTime,
                    OpenSaleTime = requestData.OpenSaleTime,
                    CloseSaleTime = requestData.CloseSaleTime,
                    CheckInTime = requestData.CheckInTime,
                    CheckInEndTime = requestData.CheckInEndTime,
                    Duration = requestData.Duration,
                    ResponsibleStaff = requestData.ResponsibleStaff,
                    Notes = requestData.Notes
                };
                var schedule = await scheduleClient.UpdateSchedule(requestDataUpdate);
                return Json(schedule);
            }
            else
            {
                var requestInsert = new ClientRequest.TicketAPIsAdmin.ScheduleInsert
                {
                    ShowID = requestData.ShowID,
                    HallId = requestData.HallId,
                    StartTime = requestData.StartTime,
                    EndTime = requestData.EndTime,
                    OpenSaleTime = requestData.OpenSaleTime,
                    CloseSaleTime = requestData.CloseSaleTime,
                    CheckInTime = requestData.CheckInTime,
                    CheckInEndTime = requestData.CheckInEndTime,
                    Duration = requestData.Duration,
                    ResponsibleStaff = requestData.ResponsibleStaff,
                    Notes = requestData.Notes,
                    CreatedBy = IdentityHelper.Username
                };
                var schedule = await scheduleClient.InsertSchedule(requestInsert);
                return Json(schedule);
            }

        }

        [HttpPost]
        [TypeFilter(typeof(ScheduleWritePermissionFilter), Arguments = new object[] { true })]
        public async Task<IActionResult> SaveDataScheduleStep2([FromForm] SaveScheduleModel requestData)
        {
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled") && !IdentityHelper.Permission.IsUpdate)
            {
                return Forbid();
            }
            if (requestData.ScheduleId <= 0)
            {
                NLogLogger.LogWarning($"SaveDataScheduleStep2 | ScheduleId={requestData.ScheduleId} không hợp lệ");
                return Json(new DataResponsive().returnData(EResponseCode.FAIL, "Chưa có ItemID hoặc giá hợp lệ để cập nhật"));
            }

            if (requestData.ListItems == null)
            {
                NLogLogger.LogWarning($"SaveDataScheduleStep2 | ScheduleId={requestData.ScheduleId} | ListItems=null");
                return Json(new DataResponsive().returnData(EResponseCode.FAIL, "Chưa có ItemID hoặc giá hợp lệ để cập nhật"));
            }

            if (requestData.ListItems.Count == 0)
            {
                NLogLogger.LogWarning($"SaveDataScheduleStep2 | ScheduleId={requestData.ScheduleId} | ListItems rỗng");
                return Json(new DataResponsive().returnData(EResponseCode.FAIL, "Chưa có ItemID hoặc giá hợp lệ để cập nhật"));
            }

            for (var index = 0; index < requestData.ListItems.Count; index++)
            {
                var item = requestData.ListItems[index];
                if (item.ItemID <= 0)
                {
                    NLogLogger.LogWarning($"SaveDataScheduleStep2 | ScheduleId={requestData.ScheduleId} | ListItems[{index}].ItemID={item.ItemID} không hợp lệ");
                    return Json(new DataResponsive().returnData(EResponseCode.FAIL, "Chưa có ItemID hoặc giá hợp lệ để cập nhật"));
                }

                if (item.Price < 0)
                {
                    NLogLogger.LogWarning($"SaveDataScheduleStep2 | ScheduleId={requestData.ScheduleId} | ListItems[{index}].Price={item.Price} không hợp lệ | ItemID={item.ItemID}");
                    return Json(new DataResponsive().returnData(EResponseCode.FAIL, "Chưa có ItemID hoặc giá hợp lệ để cập nhật"));
                }
            }

            var listItem = requestData.ListItems.Select(x => new
            {
                x.ItemID,
                x.Price
            });
            var resSetPrice = await scheduleClient.SetPrice(new ClientRequest.TicketAPIsAdmin.ScheduleSetPrice()
            {
                PriceJson = listItem.ObjectToString(),
                DynamicRuleIdsJson = "[]",
                ScheduleId = requestData.ScheduleId,
                ModifiedBy = IdentityHelper.Username
            });
            return Json(resSetPrice);
        }

        [HttpPost]
        [AllowPermission("ScheduleManager", UserPermission.IsDelete)]
        public async Task<IActionResult> DeleteSchedule([FromForm] ClientRequest.TicketAPIsAdmin.ScheduleDelete requestData)
        {
            requestData.ModifiedBy = IdentityHelper.Username;
            var schedule = await scheduleClient.DeleteSchedule(requestData);
            return Json(schedule);
        }
        [HttpPost]
        [AllowPermission("ScheduleManager", UserPermission.IsUpdate)]
        public async Task<IActionResult> ChangeStatus([FromForm] ClientRequest.TicketAPIsAdmin.ScheduleChangeStatus requestData)
        {
            requestData.ModifiedBy = IdentityHelper.Username;
            var schedule = await scheduleClient.ChangeStatus(requestData);
            return Json(schedule);
        }

        [AllowPermission("ScheduleManager", UserPermission.IsRead)]
        public async Task<IActionResult> GetShowSeatMapJson(int scheduleId)
        {
            try
            {
                var response = await scheduleClient.GetSeatMapJson(new ClientRequest.TicketAPIsAdmin.ScheduleGetSeatMapJson
                {
                    ScheduleId = scheduleId
                });
                return Json(response);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION, "Không tải được sơ đồ ghế"));
        }
        [HttpPost]
        [AllowPermission("ScheduleManager", UserPermission.IsUpdate)]
        public async Task<IActionResult> LockSeats([FromForm] ClientRequest.TicketAPIsAdmin.ScheduleLockSeats requestData)
        {
            requestData.LockedBy = IdentityHelper.Username;
            var result = await scheduleClient.LockSeats(requestData);
            return Json(result);
        }
    }
}
