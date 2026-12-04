using System;
using System.Linq;
using System.Threading.Tasks;
using APIClient.Ticket.Admin.IAPIClient;
using CMS.Helpers;
using CMS.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Request = APIClient.Ticket.Admin.Models.ClientRequest.TicketAPIsAdmin;

namespace CMS.Controllers
{
    [Authorize]
    public class VoucherController : Controller
    {
        private readonly IVoucherClient _voucherClient;
        private readonly APIClient.Ticket.Admin.APIClient.IScheduleClient _scheduleClient;

        public VoucherController(IVoucherClient voucherClient, APIClient.Ticket.Admin.APIClient.IScheduleClient scheduleClient)
        {
            _voucherClient = voucherClient;
            _scheduleClient = scheduleClient;
        }

        [AllowPermission("VoucherManagement", UserPermission.IsRead)]
        public async Task<IActionResult> VoucherManagement()
        {
            var req = new Request.ScheduleGetList
            {
                PageIndex = 1,
                PageSize = 100 
            };
            var schedRes = await _scheduleClient.GetScheduleList(req);
            ViewBag.Schedules = schedRes?.Data?.Schedules ?? new System.Collections.Generic.List<APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin.ScheduleDto>();
            
            return View();
        }

        [AllowPermission("VoucherManagement", UserPermission.IsRead)]
        public async Task<IActionResult> VoucherGetList(Request.VoucherGetList requestData)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest("Dữ liệu bộ lọc chưa hợp lệ.");
                }
                
                requestData.PageIndex = Math.Max(1, requestData.PageIndex);
                if (requestData.PageSize <= 0) requestData.PageSize = 20;

                var response = await _voucherClient.GetList(requestData);
                NLogLogger.LogInfo($"[CMS.VoucherController] API response.ResponseCode={response?.ResponseCode}, DataIsNull={response?.Data == null}, Data.TotalRecords={response?.Data?.TotalRecords}, Data.Vouchers.Count={response?.Data?.Vouchers?.Count}");
                
                ViewBag.PageIndex = requestData.PageIndex;
                ViewBag.PageSize = requestData.PageSize;

                if (response == null || response.Data == null || response.ResponseCode <= 0)
                {
                    return StatusCode(503, "Không tải được danh sách ưu đãi. Vui lòng thử lại.");
                }
                
                return PartialView(response.Data);
            }
            catch (Exception ex)
            {
                NLogLogger.LogWarning("Voucher read dependency failed; payload omitted.");
                return StatusCode(503, "Không tải được dữ liệu ưu đãi. Vui lòng thử lại.");
            }
        }

        [AllowPermission("VoucherManagement", UserPermission.IsRead)]
        public IActionResult VoucherHistory()
        {
            return View();
        }

        [AllowPermission("VoucherManagement", UserPermission.IsRead)]
        public async Task<IActionResult> VoucherGetUsageHistory(Request.VoucherGetUsageHistory requestData)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest("Dữ liệu bộ lọc chưa hợp lệ.");
                }
                
                requestData.PageIndex = Math.Max(1, requestData.PageIndex);
                if (requestData.PageSize <= 0) requestData.PageSize = 20;

                var response = await _voucherClient.GetUsageHistory(requestData);
                
                ViewBag.PageIndex = requestData.PageIndex;
                ViewBag.PageSize = requestData.PageSize;

                if (response == null || response.Data == null || response.ResponseCode <= 0)
                {
                    return StatusCode(503, "Không tải được lịch sử ưu đãi. Vui lòng thử lại.");
                }
                
                return PartialView(response.Data);
            }
            catch (Exception ex)
            {
                NLogLogger.LogWarning("Voucher read dependency failed; payload omitted.");
                return StatusCode(503, "Không tải được dữ liệu ưu đãi. Vui lòng thử lại.");
            }
        }

        [HttpPost]
        [LocalVoucherWrite("Save")]
        public async Task<IActionResult> SaveVoucher([FromForm] Request.VoucherSave requestData)
        {
            try
            {
                // Validate required fields
                if (string.IsNullOrWhiteSpace(requestData.VoucherCode))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Mã giảm giá không được để trống"));
                }
                if (string.IsNullOrWhiteSpace(requestData.VoucherName))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Tên chương trình không được để trống"));
                }
                if (requestData.DiscountValue <= 0)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Mức giảm giá phải lớn hơn 0"));
                }
                if (requestData.DiscountType == "PERCENT" && requestData.DiscountValue > 100)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Mức giảm giá theo phần trăm không được vượt quá 100%"));
                }
                
                // Validate Dates
                if (requestData.EndTime.HasValue && requestData.EndTime.Value <= requestData.StartTime)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Thời gian kết thúc phải lớn hơn thời gian bắt đầu"));
                }

                requestData.UserAction = IdentityHelper.Username;
                var result = await _voucherClient.Save(requestData);
                return Json(result);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, "VoucherController.SaveVoucher");
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        [HttpPost]
        [LocalVoucherWrite("IsUpdate")]
        public async Task<IActionResult> ChangeStatus([FromForm] Request.VoucherChangeStatus requestData)
        {
            if (requestData.VoucherID <= 0 || string.IsNullOrEmpty(requestData.Status))
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
            }
            requestData.UserAction = IdentityHelper.Username;
            var result = await _voucherClient.ChangeStatus(requestData);
            return Json(result);
        }

        [HttpPost]
        [LocalVoucherWrite("IsDelete")]
        public async Task<IActionResult> Delete([FromForm] Request.VoucherDelete requestData)
        {
            if (requestData.VoucherID <= 0)
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
            }
            requestData.UserAction = IdentityHelper.Username;
            var result = await _voucherClient.Delete(requestData);
            return Json(result);
        }

        [HttpGet]
        [AllowPermission("VoucherManagement", UserPermission.IsRead)]
        public async Task<IActionResult> GetById(long id)
        {
            if (id <= 0) return BadRequest();
            var result = await _voucherClient.GetById(id);
            return Json(result);
        }

        [HttpPost]
        [LocalVoucherWrite("IsUpdate")]
        public async Task<IActionResult> ToggleVisible([FromForm] Request.VoucherToggleVisible requestData)
        {
            if (requestData.VoucherID <= 0)
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
            }
            requestData.UserAction = IdentityHelper.Username;
            var result = await _voucherClient.ToggleVisible(requestData);
            return Json(result);
        }

        [HttpPost]
        [AllowPermission("VoucherManagement", UserPermission.IsRead)]
        public async Task<IActionResult> GetAudienceMembers([FromForm] Request.VoucherGetAudienceMembers requestData)
        {
            try
            {
                if (requestData.VoucherID <= 0)
                {
                    return PartialView("VoucherGetAudienceMembers", new APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin.VoucherGetAudienceMembersResponse());
                }

                var response = await _voucherClient.GetAudienceMembers(requestData);
                ViewBag.PageIndex = requestData.PageIndex;
                ViewBag.PageSize = requestData.PageSize;
                ViewBag.Keyword = requestData.Keyword;

                if (response == null || response.Data == null || response.ResponseCode <= 0)
                {
                    return StatusCode(503, "Không tải được danh sách áp dụng. Vui lòng thử lại.");
                }
                
                return PartialView("VoucherGetAudienceMembers", response.Data);
            }
            catch (Exception ex)
            {
                NLogLogger.LogWarning("Voucher read dependency failed; payload omitted.");
                return StatusCode(503, "Không tải được dữ liệu ưu đãi. Vui lòng thử lại.");
            }
        }
    }
}
