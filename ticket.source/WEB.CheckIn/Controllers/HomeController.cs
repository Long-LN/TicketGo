using DataAccess.Ticket.DTO;
using Microsoft.AspNetCore.Mvc;
using Model.AppCheckIn;
using WEB.CheckIn.Models;
using WEB.CheckIn.Services;

namespace WEB.CheckIn.Controllers;

public class HomeController : Controller
{
    private readonly IGateWebServiceClient _apiClient;

    public HomeController(IGateWebServiceClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index(string keyword = null)
    {
        // 1. Kiểm tra session, nếu chưa login thì đá về trang Login
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("AccessToken")))
            return RedirectToAction("Login", "Account");

        // 2. Gọi API lấy danh sách suất diễn
        var request = new GateWebGetActiveSchedulesRequestData { Keyword = keyword };
        var response = await _apiClient.GetActiveSchedules(request);

        // 3. Trả về View kèm list dữ liệu
        var listSchedules = response?.Data ?? new List<GateWebScheduleDto>();
        return View(listSchedules);
    }
    public async Task<IActionResult> History(string keyword = null)
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("AccessToken")))
            return RedirectToAction("Login", "Account");

        var request = new GateWebGetActiveSchedulesRequestData
        {
            Keyword = keyword,
        };

        var response = await _apiClient.GetActiveSchedules(request);
        var listHistory = response?.Data?.Where(x => x.SortPriority == 3)
            .OrderByDescending(x => x.StartTime).ToList() ?? new List<GateWebScheduleDto>();

        return View(listHistory);
    }

    [HttpGet]
    public async Task<IActionResult> SearchScheduleSuggestions(string keyword, bool historyOnly = false)
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("AccessToken")))
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(keyword))
        {
            return Json(new { Data = Array.Empty<object>() });
        }

        var response = await _apiClient.GetActiveSchedules(new GateWebGetActiveSchedulesRequestData
        {
            Keyword = keyword.Trim(),
        });
        var schedules = response?.Data ?? new List<GateWebScheduleDto>();
        var suggestions = schedules
            .Where(item => !historyOnly || item.SortPriority == 3)
            .Where(item => !string.IsNullOrWhiteSpace(item.ShowName))
            .GroupBy(item => item.ShowName.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .Take(8)
            .Select(item => new
            {
                item.ShowName,
                item.HallName,
                item.PosterUrl,
                Url = Url.Action(historyOnly ? "History" : "Index", "Home", new { keyword = item.ShowName }),
            }).ToList();

        return Json(new { Data = suggestions });
    }

    public async Task<IActionResult> HistoryDetail(int scheduleId)
    {
        HistoryDetailViewModel model = new HistoryDetailViewModel();
        if (scheduleId <= 0) return RedirectToAction("History");
        var historyList = await _apiClient.GetActiveSchedules(new GateWebGetActiveSchedulesRequestData());
        model.scheduleDto = historyList?.Data?.FirstOrDefault(x => x.ScheduleId == scheduleId) ?? new GateWebScheduleDto();
        var request = new GateWebGetCheckInHistoryRequestData { ScheduleId = scheduleId };
        var response = await _apiClient.GetCheckInHistory(request);
        var resStats = await _apiClient.GetScheduleStats(new GateWebGetScheduleStatsRequestData { ScheduleId = scheduleId });
        model.CheckInHistory = response?.Data ?? new List<GateWebCheckInHistoryDto>();
        model.TotalTickets = resStats?.Data?.TotalTickets ?? 0;
        model.CheckedInCount = resStats?.Data?.CheckedInCount ?? 0;
        return View(model);
    }
}
