using APIClient.Ticket.CDN.IAPIClient;
using APIClient.Ticket.CDN.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;

namespace CMS.Controllers
{
    [Authorize]
    public class MediaManagerController : Controller
    {
        private readonly IMediaClient _mediaClient;

        public MediaManagerController(IMediaClient mediaClient)
        {
            _mediaClient = mediaClient;
        }

        [CMS.Helpers.MediaPermission("modal")]
        [HttpGet]
        public IActionResult GetManagerModal()
        {
            return PartialView("_MediaManagerModal");
        }

        [CMS.Helpers.MediaPermission("read")]
        [HttpPost]
        public async Task<IActionResult> AjaxGetList([FromForm] ClientRequest.TicketAPIsCDN.GetListObjectRequestData requestData)
        {
            try
            {
                var res = await _mediaClient.GetListObject(requestData);
                return Json(res);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        [CMS.Helpers.MediaPermission("upload")]
        [HttpPost]
        public async Task<IActionResult> AjaxUpload([FromForm] ClientRequest.TicketAPIsCDN.UploadImageRequestData requestData)
        {
            try
            {
                var extension = Path.GetExtension(requestData.File?.FileName)?.ToLowerInvariant();
                if (requestData.File == null || requestData.File.Length <= 0 || requestData.File.Length > 20 * 1024 * 1024
                    || extension is not (".png" or ".jpg" or ".jpeg"))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Invalid image format, folder or size."));
                }
                requestData.FileName = Guid.NewGuid().ToString();
                requestData.AllowSvg = false;
                var res = await _mediaClient.UploadImage(requestData);
                if (res == null)
                {
                    return Json(new DataResponsive().returnData(-99,
                        "Máy chủ lưu ảnh không trả dữ liệu. Vui lòng thử lại sau."));
                }
                return Json(res);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        [CMS.Helpers.MediaPermission("delete")]
        [HttpPost]
        public async Task<IActionResult> AjaxDelete([FromForm] ClientRequest.TicketAPIsCDN.DeleteObjectByFullPathRequestData requestData)
        {
            try
            {
                var configuration = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
                if (configuration.GetValue<bool>("Ticket:Local:Enabled"))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                        "Ảnh trong thư viện được giữ để bảo toàn nội dung đã lưu."));
                }
                var mediaRoot = configuration["ImageUrlOptions:ImageRootUrl"];
                if (ContentSecurity.TryGetMediaPath(requestData.FullPath, mediaRoot, out var path))
                {
                    var folder = path.Split('/')[0];
                    if (folder is "Banner" or "SiteService" or "BusinessSector")
                    {
                        return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                            "Ảnh đã lưu được giữ lại. Chỉ hủy ảnh tạm qua luồng upload của module."));
                    }
                }
                var res = await _mediaClient.DeleteObject(requestData);
                return Json(res);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }
    }
}
