using Microsoft.AspNetCore.Mvc;

namespace WEB.Ticket.Controllers
{
    public class AccountModalController : Controller
    {
        internal const string LocalPasswordChanged = nameof(LocalPasswordChanged);

        [HttpGet("modal-tai-khoan/{state}")]
        public IActionResult Show(string state)
        {
            if (Lib.Utils.Config.configuration["Ticket:Local:Enabled"]?.Equals("true", StringComparison.OrdinalIgnoreCase) == true)
            {
                Response.Headers.CacheControl = "no-store";
                if (state == "change-password")
                {
                    if (User.Identity?.IsAuthenticated != true) return Unauthorized();
                    ViewData["LocalPasswordChange"] = true;
                    return PartialView("~/Views/Shared/AccountModals/_ChangePassword.cshtml");
                }
                if (state == "password-success")
                {
                    if (TempData[LocalPasswordChanged] is not true) return NotFound();
                    ViewData["LocalPasswordChange"] = true;
                    return PartialView("~/Views/Shared/AccountModals/_PasswordSuccess.cshtml");
                }
                return StatusCode(503, "Chức năng tài khoản này chưa mở trên website local.");
            }
            var view = state switch
            {
                "forgot" => "~/Views/Shared/AccountModals/_ForgotPassword.cshtml",
                "forgot-otp" => "~/Views/Shared/AccountModals/_ForgotOtp.cshtml",
                "forgot-email" => "~/Views/Shared/AccountModals/_ForgotEmail.cshtml",
                "reset-password" => "~/Views/Shared/AccountModals/_ResetPassword.cshtml",
                "password-success" => "~/Views/Shared/AccountModals/_PasswordSuccess.cshtml",
                "change-password" => "~/Views/Shared/AccountModals/_ChangePassword.cshtml",
                _ => null
            };

            return view == null ? NotFound() : PartialView(view);
        }
    }
}
