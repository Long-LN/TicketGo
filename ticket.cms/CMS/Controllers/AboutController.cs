using APIClient.Ticket.Admin.IAPIClient;
using CMS.Helpers;
using CMS.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;

namespace CMS.Controllers;

[Authorize]
public sealed class AboutController : Controller
{
    private readonly IAboutClient client;

    public AboutController(IAboutClient client)
    {
        this.client = client;
    }

    [HttpGet]
    [AllowPermission("AboutManage", UserPermission.IsRead)]
    public async Task<IActionResult> AboutManage()
    {
        ViewData["Title"] = "Giới thiệu";
        try
        {
            var response = await client.GetAbout();
            if (response == null)
            {
                ViewBag.ReadFailed = true;
            }
            return View(response?.AboutInfo);
        }
        catch (Exception ex)
        {
            NLogLogger.LogWarning($"About read failed: {ex.GetType().Name}");
            ViewBag.ReadFailed = true;
            return View();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [AllowPermission("AboutManage", UserPermission.IsUpdate)]
    public async Task<IActionResult> Update([FromForm] AboutEditModel input)
    {
        if (!ModelState.IsValid || input.ContentHTML == null)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        try
        {
            var response = await client.UpdateAbout(new Request.AboutUpdate
            {
                ContentHTML = input.ContentHTML,
                UpdatedBy = IdentityHelper.Username
            });
            if (response == null)
            {
                return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
            return Json(response);
        }
        catch (Exception ex)
        {
            // ContentHTML can contain private content; record only the operation and error type.
            NLogLogger.LogWarning($"About update failed: {ex.GetType().Name}");
            return StatusCode(StatusCodes.Status500InternalServerError, new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
    }
}
