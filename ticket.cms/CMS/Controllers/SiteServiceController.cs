using APIClient.Ticket.Admin.IAPIClient;
using CMS.Helpers;
using CMS.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;

namespace CMS.Controllers;

public sealed class SiteServiceController : Controller
{
    private readonly ISystemManageClient client;

    public SiteServiceController(ISystemManageClient client)
    {
        this.client = client;
    }

    [Authorize]
    [AllowPermission("SiteServiceManage", UserPermission.IsRead)]
    [HttpGet("SiteService/SiteServiceManage")]
    [HttpGet("SystemManage/SiteServiceManage")]
    public IActionResult SiteServiceManage()
    {
        return View();
    }

    [Authorize]
    [AllowPermission("SiteServiceManage", UserPermission.IsRead)]
    [HttpGet]
    public async Task<IActionResult> GetList([FromQuery] SiteServiceGetList_RequestData input)
    {
        if (!ModelState.IsValid)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        try
        {
            var response = await client.SiteService_GetList(new Request.SiteServiceGetList
            {
                Keyword = input.Keyword, ActionType = input.ActionType, Status = input.Status,
                PageIndex = input.PageIndex, PageSize = input.PageSize
            });
            if (response == null)
            {
                NLogLogger.LogWarning("SiteService: Admin API không trả phản hồi hợp lệ.");
                return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
            return Json(response);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            return StatusCode(StatusCodes.Status500InternalServerError, new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
    }

    [Authorize]
    [AllowPermission("SiteServiceManage", UserPermission.IsRead)]
    [HttpGet]
    public async Task<IActionResult> GetDetail([FromQuery] SiteServiceGetById_RequestData input)
    {
        if (!ModelState.IsValid)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        try
        {
            var response = await client.SiteService_GetById(new Request.SiteServiceGetById { ServiceId = input.ServiceId });
            if (response == null)
            {
                NLogLogger.LogWarning("SiteService: Admin API không trả phản hồi hợp lệ.");
                return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
            return Json(response);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            return StatusCode(StatusCodes.Status500InternalServerError, new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
    }

    [Authorize]
    [AllowPermission("SiteServiceManage", UserPermission.IsInsert)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Insert([FromBody] SiteServiceInsert_RequestData input)
    {
        if (!ModelState.IsValid)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        try
        {
            var request = new Request.SiteServiceInsert
            {
                // Audit lấy từ người đăng nhập CMS, không dùng giá trị do trình duyệt gửi lên.
                CreatedBy = IdentityHelper.Username,
                Icon = input.Icon,
                Title = input.Title,
                Description = input.Description,
                Content = input.Content,
                DetailContent = input.DetailContent,
                LinkCta = input.LinkCta,
                Hotline = input.Hotline,
                Zalo = input.Zalo,
                HasRegister = input.HasRegister,
                ActionType = input.ActionType
            };
            var response = await client.SiteService_Insert(request);
            if (response == null)
            {
                NLogLogger.LogWarning("SiteService: Admin API không trả phản hồi hợp lệ.");
                return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
            return Json(response);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            return StatusCode(StatusCodes.Status500InternalServerError, new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
    }

    [Authorize]
    [AllowPermission("SiteServiceManage", UserPermission.IsUpdate)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update([FromBody] SiteServiceUpdate_RequestData input)
    {
        if (!ModelState.IsValid)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        try
        {
            var request = new Request.SiteServiceUpdate
            {
                // Audit lấy từ người đăng nhập CMS, không dùng giá trị do trình duyệt gửi lên.
                UpdatedBy = IdentityHelper.Username,
                ServiceId = input.ServiceId,
                Icon = input.Icon,
                Title = input.Title,
                Description = input.Description,
                Content = input.Content,
                DetailContent = input.DetailContent,
                LinkCta = input.LinkCta,
                Hotline = input.Hotline,
                Zalo = input.Zalo,
                HasRegister = input.HasRegister,
                ActionType = input.ActionType
            };
            var response = await client.SiteService_Update(request);
            if (response == null)
            {
                NLogLogger.LogWarning("SiteService: Admin API không trả phản hồi hợp lệ.");
                return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
            return Json(response);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            return StatusCode(StatusCodes.Status500InternalServerError, new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
    }

    [Authorize]
    [AllowPermission("SiteServiceManage", UserPermission.IsDelete)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete([FromBody] SiteServiceDelete_RequestData input)
    {
        if (!ModelState.IsValid)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        try
        {
            var response = await client.SiteService_Delete(
                new Request.SiteServiceDelete { ServiceId = input.ServiceId, DeletedBy = IdentityHelper.Username });
            if (response == null)
            {
                NLogLogger.LogWarning("SiteService: Admin API không trả phản hồi hợp lệ.");
                return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
            return Json(response);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            return StatusCode(StatusCodes.Status500InternalServerError, new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
    }

    [Authorize]
    [AllowPermission("SiteServiceManage", UserPermission.IsUpdate)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BatchReorder([FromBody] SiteServiceBatchReorder_RequestData input)
    {
        if (!ModelState.IsValid)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        try
        {
            var request = new Request.SiteServiceBatchReorder
            {
                UpdatedBy = IdentityHelper.Username,
                Items = input.Items.Select(x => new Request.SiteServiceReorderItem
                {
                    ServiceId = x.ServiceId,
                    Position = x.Position
                }).ToList()
            };
            var response = await client.SiteService_BatchReorder(request);
            if (response == null)
            {
                NLogLogger.LogWarning("SiteService: Admin API không trả phản hồi hợp lệ.");
                return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
            return Json(response);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            return StatusCode(StatusCodes.Status500InternalServerError, new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
    }

}
