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

public sealed class BusinessSectorController : Controller
{
    private readonly ISystemManageClient client;

    public BusinessSectorController(ISystemManageClient client)
    {
        this.client = client;
    }

    [Authorize]
    [AllowPermission("BusinessSectorManage", UserPermission.IsRead)]
    [HttpGet("BusinessSector/BusinessSectorManage")]
    [HttpGet("SystemManage/BusinessSectorManage")]
    public IActionResult BusinessSectorManage()
    {
        return View();
    }

    [Authorize]
    [AllowPermission("BusinessSectorManage", UserPermission.IsRead)]
    [HttpGet]
    public async Task<IActionResult> GetList([FromQuery] BusinessSectorGetList_RequestData input)
    {
        if (!ModelState.IsValid)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        try
        {
            var response = await client.BusinessSector_GetList(new Request.BusinessSectorGetList
            {
                Keyword = input.Keyword, Status = input.Status,
                PageIndex = input.PageIndex, PageSize = input.PageSize
            });
            if (response == null)
            {
                NLogLogger.LogWarning("BusinessSector: Admin API không trả phản hồi hợp lệ.");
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
    [AllowPermission("BusinessSectorManage", UserPermission.IsRead)]
    [HttpGet]
    public async Task<IActionResult> GetDetail([FromQuery] BusinessSectorGetById_RequestData input)
    {
        if (!ModelState.IsValid)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        try
        {
            var response = await client.BusinessSector_GetById(
                new Request.BusinessSectorGetById { SectorId = input.SectorId });
            if (response == null)
            {
                NLogLogger.LogWarning("BusinessSector: Admin API không trả phản hồi hợp lệ.");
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
    [AllowPermission("BusinessSectorManage", UserPermission.IsInsert)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Insert([FromBody] BusinessSectorInsert_RequestData input)
    {
        if (!ModelState.IsValid)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        try
        {
            var request = new Request.BusinessSectorInsert
            {
                // Audit lấy từ người đăng nhập CMS, không dùng giá trị do trình duyệt gửi lên.
                CreatedBy = IdentityHelper.Username,
                Position = input.Position,
                Icon = input.Icon,
                Title = input.Title,
                Description = input.Description,
                LinkCta = input.LinkCta
            };
            var response = await client.BusinessSector_Insert(request);
            if (response == null)
            {
                NLogLogger.LogWarning("BusinessSector: Admin API không trả phản hồi hợp lệ.");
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
    [AllowPermission("BusinessSectorManage", UserPermission.IsUpdate)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update([FromBody] BusinessSectorUpdate_RequestData input)
    {
        if (!ModelState.IsValid)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        try
        {
            var request = new Request.BusinessSectorUpdate
            {
                // Audit lấy từ người đăng nhập CMS, không dùng giá trị do trình duyệt gửi lên.
                UpdatedBy = IdentityHelper.Username,
                SectorId = input.SectorId,
                Position = input.Position,
                Icon = input.Icon,
                Title = input.Title,
                Description = input.Description,
                LinkCta = input.LinkCta
            };
            var response = await client.BusinessSector_Update(request);
            if (response == null)
            {
                NLogLogger.LogWarning("BusinessSector: Admin API không trả phản hồi hợp lệ.");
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
    [AllowPermission("BusinessSectorManage", UserPermission.IsDelete)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete([FromBody] BusinessSectorDelete_RequestData input)
    {
        if (!ModelState.IsValid)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        try
        {
            var response = await client.BusinessSector_Delete(
                new Request.BusinessSectorDelete { SectorId = input.SectorId, DeletedBy = IdentityHelper.Username });
            if (response == null)
            {
                NLogLogger.LogWarning("BusinessSector: Admin API không trả phản hồi hợp lệ.");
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
