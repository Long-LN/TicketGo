using Lib.Utils;
using Microsoft.AspNetCore.Mvc;
using Model.AppCheckIn;
using WEB.CheckIn.Helpers;
using WEB.CheckIn.Models;
using WEB.CheckIn.Services;

namespace WEB.CheckIn.Controllers;

public class AccountController : Controller
{
    private readonly IGateWebServiceClient _apiClient; // Interface gọi API bạn đã viết

    public AccountController(IGateWebServiceClient apiClient)
    {
        _apiClient = apiClient;
    }

    [HttpGet]
    public IActionResult Login() => View();

    [HttpPost]
    public async Task<IActionResult> Login(GateWebLoginRequestData model)
    {
        model.ClientIP = IdentityHelper.ClientIP();
        model.RequestID = DateTime.Now.Ticks.ToString();
        //if (!ModelState.IsValid) return View(model);

        model.Password = Encrypt.MD5(model.Password); // Hash mật khẩu trước khi gửi
        var response = await _apiClient.GateWebLogin(model);

        if (response != null && response.ResponseCode == 1)
        {
            // 1. Lưu AccessToken vào Session để các API sau sử dụng
            HttpContext.Session.SetString("AccessToken", response.Data.AccessToken);

            // 2. Có thể lưu thêm thông tin User để hiển thị trên Header
            HttpContext.Session.SetString("UserName", model.UserName);

            return RedirectToAction("Index", "Home"); // Chuyển đến màn hình chọn Suất diễn
        }

        ModelState.AddModelError(string.Empty, response?.Description ?? "Lỗi kết nối máy chủ");
        return View(model);
    }
    public async Task<IActionResult> Profile()
    {
        var res =  await _apiClient.GetAccountInfo(new GetAccountInfoRequestData
        {
            UserName = HttpContext.Session.GetString("UserName"),
            RequestID = DateTime.Now.Ticks.ToString(),
        });
        if (res == null || res.Data == null)
        {
            return RedirectToAction("Index", "Home");
        }
        var model = new GateWebAccountDto
        {
            Username = res?.Data?.Username,
            FullName = res?.Data?.FullName,
            Email = res?.Data?.Email,
        };
        return View(model);
    }
    public async Task<IActionResult> Logout()
    {
        var token = HttpContext.Session.GetString("AccessToken");
        if (!string.IsNullOrEmpty(token))
        {
            await _apiClient.GateWebLogout(new GateWebLogoutRequestData { AccessToken = token });
        }
        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }
}
