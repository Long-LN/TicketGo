using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Identity.WebTicket;
using Lib.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Model.HomePage;

namespace WEB.Ticket.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        private readonly IHomePageClient _homePageClient;
        private readonly IUserClient _userClient;

        public AccountController(IHomePageClient homePageClient, IUserClient userClient)
        {
            _homePageClient = homePageClient;
            _userClient = userClient;
        }

        [Route("thong-tin-tai-khoan")]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                Response.Headers.CacheControl = "no-store";
                if (HttpContext.Items[typeof(LocalCustomerProfile)] is LocalCustomerProfile)
                {
                    var client = HttpContext.RequestServices.GetRequiredService<ILocalCustomerClient>();
                    var result = await client.ProfileAsync(IdentityHelper.CurrentAccount.ShortAccessToken, HttpContext.RequestAborted);
                    if (result.StatusCode == 200 && result.Result.Status && result.Result.Data != null)
                        return View("LocalProfile", result.Result.Data);
                    return StatusCode(result.StatusCode, "Chưa tải được hồ sơ. Vui lòng thử lại sau.");
                }
                return Unauthorized();
            }
            var userId = IdentityHelper.CurrentAccount.UserId;
            var response = await _homePageClient.GetMyProfile(new ClientRequest.CircusAPIs.HomePageGetMyProfile
            {
                UserId = userId
            });

            if (response.ResponseCode > 0 && response.Data != null)
            {
                ViewBag.UserProfile = response.Data;
            }

            return View();
        }

        [Route("doi-mat-khau")]
        [Authorize]
        public IActionResult ChangePassword()
        {
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled")) return LocalRedirect(Url.Content("~/") + "?accountModal=change-password");
            return Redirect("/thong-tin-tai-khoan?accountModal=change-password");
        }

        [HttpPost]
        [Route("doi-mat-khau")]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest model)
        {
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                Response.Headers.CacheControl = "no-store";
                try { await HttpContext.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(HttpContext); }
                catch (AntiforgeryValidationException) { return BadRequest(); }
                if (!ModelState.IsValid || model == null) return BadRequest();
                var result = await HttpContext.RequestServices.GetRequiredService<ILocalCustomerClient>().PasswordAsync(new LocalCustomerPasswordChange
                {
                    CurrentPassword = model.CurrentPassword ?? "", NewPassword = model.NewPassword ?? "", ConfirmPassword = model.ConfirmPassword ?? ""
                }, IdentityHelper.CurrentAccount.ShortAccessToken, HttpContext.RequestAborted);
                if (result.StatusCode == 200 && result.Result.Status)
                {
                    await HttpContext.SignOutAsync("LoginAuthen"); HttpContext.Session.Clear();
                    TempData[AccountModalController.LocalPasswordChanged] = true;
                }
                return StatusCode(result.StatusCode, result.Result);
            }
            if (model == null || string.IsNullOrEmpty(model.CurrentPassword) || string.IsNullOrEmpty(model.NewPassword))
            {
                return Json(new { success = false, message = "Vui lòng nhập đầy đủ thông tin." });
            }

            if (model.NewPassword != model.ConfirmPassword)
            {
                return Json(new { success = false, message = "Mật khẩu xác nhận không khớp." });
            }

            var userId = IdentityHelper.CurrentAccount.UserId;
            var response = await _userClient.ChangePassword(new ClientRequest.CircusAPIs.UserChangePassword
            {
                UserId = userId,
                CurrentPassword = Encrypt.MD5(model.CurrentPassword),
                NewPassword = model.NewPassword
            });

            if (response.ResponseCode > 0)
            {
                return Json(new { success = true, message = "Bạn đã đổi mật khẩu thành công!" });
            }

            return Json(new { success = false, message = response.Description ?? "Có lỗi xảy ra, vui lòng thử lại sau." });
        }

        [HttpPost]
        [Route("thong-tin-tai-khoan")]
        [Authorize]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest model)
        {
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                Response.Headers.CacheControl = "no-store";
                try { await HttpContext.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(HttpContext); }
                catch (AntiforgeryValidationException) { return BadRequest(); }
                if (!ModelState.IsValid || model == null) return BadRequest();
                var result = await HttpContext.RequestServices.GetRequiredService<ILocalCustomerClient>().UpdateProfileAsync(new LocalCustomerProfileUpdate
                {
                    Fullname = model.Fullname ?? "", Email = model.Email ?? "", Phone = model.Phone ?? "", DoB = model.DoB, Gender = model.Gender
                }, IdentityHelper.CurrentAccount.ShortAccessToken, HttpContext.RequestAborted);
                return StatusCode(result.StatusCode, result.Result);
            }
            if (model == null || string.IsNullOrEmpty(model.Fullname))
            {
                return Json(new { success = false, message = "Vui lòng nhập họ tên." });
            }

            if (string.IsNullOrWhiteSpace(model.Email))
            {
                return Json(new { success = false, message = "Vui lòng nhập Email." });
            }

            var email = model.Email.Trim();
            if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                return Json(new { success = false, message = "Email không hợp lệ." });
            }

            var userId = IdentityHelper.CurrentAccount.UserId;
            var response = await _userClient.UpdateProfile(new ClientRequest.CircusAPIs.UserUpdateProfile
            {
                UserId = userId,
                Fullname = model.Fullname,
                Email = email,
                DoB = model.DoB,
                Gender = model.Gender
            });

            if (response.ResponseCode > 0)
            {
                var currentAccount = IdentityHelper.CurrentAccount;
                currentAccount.Fullname = model.Fullname;
                currentAccount.Email = email;
                await IdentityHelper.SetAuthen(currentAccount);

                return Json(new { success = true, message = "Cập nhật thông tin thành công!" });
            }

            return Json(new { success = false, message = response.Description ?? "Có lỗi xảy ra, vui lòng thử lại sau." });
        }
    }

    public class ChangePasswordRequest
    {
        public string? CurrentPassword { get; set; }
        public string? NewPassword { get; set; }
        public string? ConfirmPassword { get; set; }
    }

    public class UpdateProfileRequest
    {
        public string? Fullname { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public DateTime? DoB { get; set; }
        public byte? Gender { get; set; }
    }
}
