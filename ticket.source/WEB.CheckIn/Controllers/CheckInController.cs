using DataAccess.Ticket.DTO;
using Lib.Utils;
using Microsoft.AspNetCore.Mvc;
using Model.AppCheckIn;
using WEB.CheckIn.Services;

namespace WEB.CheckIn.Controllers;

public class CheckInController : Controller
{
    private readonly IGateWebServiceClient _apiClient;

    public CheckInController(IGateWebServiceClient apiClient)
    {
        _apiClient = apiClient;
    }

    // 1. Màn hình quét Camera (Giao diện bạn vừa gửi)
    [HttpGet]
    public async Task<IActionResult> Scan(int scheduleId)
    {
        if (scheduleId <= 0) return RedirectToAction("Index", "Home");
        var resData = await _apiClient.GetScheduleDetail(scheduleId);
        ViewBag.ScheduleId = scheduleId;
        return View(resData?.Data?.ScheduleDetail ?? null);
    }
    [HttpPost]
    public async Task<IActionResult> AutoCheckIn([FromBody] GateWebValidateTicketQRRequestData request)
    {
        try
        {
            // Bước 1: Validate mã QR
            var validateRes = await _apiClient.GateWebValidateTicketQR(request);

            if (validateRes?.ResponseCode == 1) // Nếu vé hợp lệ
            {
                // Bước 2: Gọi luôn API Confirm (Ghi nhận vào DB)
                var confirmRequest = new GateWebConfirmCheckInRequestData
                {
                    TicketID = validateRes.Data.TicketID,
                    ScheduleId = request.ScheduleId,
                    ScannedBy = HttpContext.Session.GetString("UserName") ?? "Unknown"
                };

                var confirmRes = await _apiClient.ConfirmTicketCheckIn(confirmRequest);
                if (confirmRes?.ResponseCode == 1)
                {
                    // Check-in thành công, trả về thông tin vé
                    return Json(validateRes);
                }
                return Json(confirmRes);
            }

            // Trả về lỗi nếu Validate không thành công (Vé sai, vé đã dùng...)
            return Json(validateRes);
        }
        catch (Exception ex)
        {
            return Json(new { responseCode = -99, responseMessage = "Lỗi hệ thống: " + ex.Message });
        }
    }
}
