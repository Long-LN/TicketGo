using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.Admin.Models.RequestData;
using APIClient.Ticket.CDN.IAPIClient;
using CMS.Helpers;
using CMS.Models;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Model.CDN;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace CMS.Controllers;

[Authorize]
public sealed class ContentMediaController(IMediaClient media, IContentMediaClient lifecycle,
    IDataProtectionProvider protection) : Controller
{
    private sealed record UploadReceipt(string FullPath, string FilePath, string Owner);
    private readonly IDataProtector receiptProtector = protection.CreateProtector("Ticket.ContentMedia.UploadReceipt.v1");

    [HttpPost]
    [ValidateAntiForgeryToken]
    [MediaPermission("upload")]
    public async Task<IActionResult> Upload([FromForm] UploadImageRequestData requestData)
    {
        bool managed = requestData.FilePath is "Banner" or "SiteService" or "BusinessSector";
        if (!ModelState.IsValid || !managed)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        try
        {
            var uploaded = await media.UploadImage(new MediaRequest.UploadImageRequestData
            {
                File = requestData.File, FilePath = requestData.FilePath
            });
            if (uploaded == null)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
            if (uploaded.ResponseCode != EResponseCode.SUCCESS.Id)
            {
                return Json(uploaded);
            }
            var request = new ContentMediaRequestData
            {
                FullPath = uploaded.Extend, FilePath = requestData.FilePath!, Actor = IdentityHelper.Username
            };
            var receipt = receiptProtector.Protect(JsonSerializer.Serialize(new UploadReceipt(
                request.FullPath, request.FilePath, IdentityHelper.UserID + ":" + IdentityHelper.Username)));
            DataResponsive? registered = null;
            // The same object/owner can be registered again after a lost response.
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    registered = await lifecycle.Register(request);
                }
                catch (Exception ex)
                {
                    NLogLogger.PublishException(ex);
                    registered = null;
                }
                if (registered?.ResponseCode == EResponseCode.SUCCESS.Id)
                {
                    return Json(uploaded);
                }
                if (registered?.ResponseCode == EResponseCode.INPUT_EMPTY_OR_INVALID.Id)
                {
                    break;
                }
            }
            bool rejected = registered?.ResponseCode == EResponseCode.INPUT_EMPTY_OR_INVALID.Id;
            NLogLogger.LogInfo(rejected
                ? "Content media registration rejected; recovery receipt issued."
                : "Content media registration outcome unknown; recovery receipt issued.");
            return Json(new DataResponsive().returnData(
                rejected ? EResponseCode.INPUT_EMPTY_OR_INVALID : EResponseCode.EXCEPTION,
                rejected ? "Đăng ký ảnh bị từ chối. Ảnh được giữ lại để xử lý an toàn."
                    : "Chưa xác nhận được trạng thái ảnh tải lên. Hệ thống sẽ thử dọn lại ảnh chưa sử dụng.",
                "recovery:" + receipt));
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [MediaPermission("upload")]
    public async Task<IActionResult> Discard([FromBody] ContentMedia_RequestData requestData)
    {
        if (!ModelState.IsValid)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        try
        {
            var result = await lifecycle.Discard(new ContentMediaRequestData
            {
                FullPath = requestData.FullPath, FilePath = requestData.FilePath, Actor = IdentityHelper.Username
            });
            return result == null
                ? StatusCode(StatusCodes.Status500InternalServerError, new DataResponsive().returnData(EResponseCode.EXCEPTION))
                : Json(result);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [MediaPermission("upload")]
    public async Task<IActionResult> Recover([FromBody] ContentMediaRecoveryRequest requestData)
    {
        bool managed = requestData.FilePath is "Banner" or "SiteService" or "BusinessSector";
        if (!ModelState.IsValid || !managed)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        UploadReceipt? receipt;
        try
        {
            receipt = JsonSerializer.Deserialize<UploadReceipt>(receiptProtector.Unprotect(requestData.Receipt));
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        bool sameFolder = string.Equals(receipt?.FilePath, requestData.FilePath);
        bool sameOwner = string.Equals(receipt?.Owner, IdentityHelper.UserID + ":" + IdentityHelper.Username);
        if (receipt == null || !sameFolder || !sameOwner)
        {
            return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
        }
        var request = new ContentMediaRequestData { FullPath = receipt.FullPath, FilePath = receipt.FilePath, Actor = IdentityHelper.Username };
        try
        {
            // A receipt proves a fresh server upload, but only Admin's state machine can authorize deletion.
            try
            {
                await lifecycle.Register(request);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            // Register may reject an existing Deleting/Deleted/Protected object; Discard safely handles each state.
            var result = await lifecycle.Discard(request);
            return result == null
                ? StatusCode(StatusCodes.Status500InternalServerError, new DataResponsive().returnData(EResponseCode.EXCEPTION))
                : Json(result);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new DataResponsive().returnData(EResponseCode.EXCEPTION));
        }
    }

}
