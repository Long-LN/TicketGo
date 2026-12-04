using APIClient.Ticket.Admin.APIClient;
using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.CDN.APIClient;
using APIClient.Ticket.CDN.IAPIClient;
using Azure.Core;
using CMS.Controllers.Common;
using CMS.Helpers;
using DataAccess.AdminAPI.DTO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Lib.Utils.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model.CDN;
using System.Net.Http;
using static APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace CMS.Controllers
{
    public class CommonController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILocationClient _locationClient;
        private readonly IMediaClient _mediaClient;
        private readonly ISystemManageClient _systemManageClient;

        public CommonController(IHttpClientFactory httpClientFactory, ILocationClient locationClient, IMediaClient mediaClient,
            ISystemManageClient systemManageClient)
        {
            _httpClientFactory = httpClientFactory;
            _locationClient = locationClient;
            _mediaClient = mediaClient;
            _systemManageClient = systemManageClient;
        }

        /// <summary>
        /// Upload JPG/JPEG/PNG qua APIs.CDN; chỉ bật SVG tĩnh an toàn cho Staff, SitePartner và Capability.
        /// CDN kiểm tra thư mục, nội dung và giới hạn 20 MB. Action này vẫn từ chối WebP;
        /// CDN hỗ trợ WebP tĩnh qua các luồng upload khác được phép.
        /// </summary>
        [HttpPost]
        [Authorize]
        [MediaPermission("upload")]
        public async Task<IActionResult> UploadImage([FromForm] UploadImageRequestData requestData)
        {
            if (string.Equals(Path.GetExtension(requestData.File?.FileName), ".webp", StringComparison.OrdinalIgnoreCase))
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "WebP is not enabled for this upload."));
            }
            var request = new APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.UploadImageRequestData
            {
                File = requestData.File,
                FileName = requestData.FileName,
                FilePath = requestData.FilePath,
                AllowSvg = new[] { "Staff", "SitePartner", "Capability" }.Contains(requestData.FilePath)
            };
            var response = await _mediaClient.UploadImage(request);
            if (response == null)
            {
                return Json(new DataResponsive().returnData(-99, "Không kết nối được máy chủ lưu ảnh. Vui lòng thử lại sau."));
            }
            return Json(response);
        }

        [HttpPost]
        [Authorize]
        [MediaPermission("delete")]
        public async Task<IActionResult> DeleteObject(string fullPath)
        {
            var configuration = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
            if (configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                    "Ảnh trong thư viện được giữ để bảo toàn nội dung đã lưu."));
            }
            var mediaRoot = configuration["ImageUrlOptions:ImageRootUrl"];
            if (ContentSecurity.TryGetMediaPath(fullPath, mediaRoot, out var path))
            {
                var folder = path.Split('/')[0];
                if (folder is "Banner" or "SiteService" or "BusinessSector")
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                        "Ảnh đã lưu được giữ lại. Chỉ hủy ảnh tạm qua luồng upload của module."));
                }
            }
            var request = new APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.DeleteObjectByFullPathRequestData
            {
                FullPath = fullPath
            };
            var response = await _mediaClient.DeleteObject(request);
            return Json(response);
        }

        [HttpPost]
        [Authorize]
        [MediaPermission("upload")]
        public async Task<IActionResult> UploadMultiImage([FromForm] UploadMultiImageRequestData requestData)
        {
            if (requestData?.Files == null || requestData.Files.Count == 0)
            {
                return Json(new[] { new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                    "Vui lòng chọn ít nhất một ảnh để tải lên.") });
            }
            if (requestData.Files?.Any(file => Path.GetExtension(file.FileName).Equals(".webp", StringComparison.OrdinalIgnoreCase)) == true)
            {
                return Json(requestData.Files.Select(_ => new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                    "WebP is not enabled for this upload.")));
            }
            var request = new APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.UploadMultiImageRequestData
            {
                FilePath = requestData.FilePath,
                Files = requestData.Files
            };
            var response = await _mediaClient.UploadMultiImage(request);
            return Json(response);
        }

        [HttpPost]
        [Authorize]
        [MediaPermission("upload")]
        public async Task<IActionResult> UploadPdf([FromForm] UploadPdfRequestData requestData)
        {
            requestData.FileName = Guid.NewGuid().ToString();
            var request = new APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.UploadPdfRequestData
            {
                FilePath = requestData.FilePath,
                File = requestData.File,
                FileName = requestData.FileName
            };
            var response = await _mediaClient.UploadPdf(request);
            return Json(response);
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Location_GetProvinces(int countryID)
        {
            var requestData = new Request.LocationGetProvince
            {
                CountryID = countryID
            };
            var response = await _locationClient.Location_GetProvinces(requestData);
            return Json(response);
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Location_GetWards(int provinceID)
        {
            var requestData = new Request.LocationGetWard
            {
                ProvinceID = provinceID
            };
            var response = await _locationClient.Location_GetWards(requestData);
            return Json(response);
        }


        [HttpGet]
        [Authorize]
        public async Task<IActionResult> HallSeatType_GetByHall(int hallID)
        {
            var list = new List<HallSeatTypeDto>();
            var requestData = new Request.HallSeatTypeGetByHall
            {
                HallID = hallID
            };
            var response = await _systemManageClient.HallSeatType_GetByHall(requestData);
            if (response?.HallSeatTypes?.Count > 0)
            {
                list = response.HallSeatTypes;
            }

            return Json(list);
        }
    }
}
