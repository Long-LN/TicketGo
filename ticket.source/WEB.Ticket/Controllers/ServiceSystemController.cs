using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Model.HomePage;
using System.Text.RegularExpressions;
using WEB.Ticket.Helpers;
using WEB.Ticket.Models;

namespace WEB.Ticket.Controllers
{
    [Route("he-thong-dich-vu")]
    public class ServiceSystemController : Controller
    {
        private readonly IHomePageClient homePageClient;

        public ServiceSystemController(IHomePageClient homePageClient)
        {
            this.homePageClient = homePageClient;
        }

        [HttpPost("dang-ky")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitRegistration([Bind("FullName,PhoneNumber,Email,InterestedProject")] HomePageSubmitConsultationRequestData request)
        {
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                ModelState.AddModelError(nameof(request.Email), "Vui lòng nhập email.");
            }
            if (string.IsNullOrWhiteSpace(request.InterestedProject))
            {
                ModelState.AddModelError(nameof(request.InterestedProject), "Vui lòng nhập nội dung quan tâm.");
            }
            if (!ModelState.IsValid)
            {
                return new ValidationFailedResult(ModelState);
            }

            var responseData = new DataResponsive<ClientResponse.CircusAPIs.HomePageConsultationModel>();
            try
            {
                var response = await homePageClient.SubmitConsultation(new ClientRequest.CircusAPIs.HomePageSubmitConsultation
                {
                    FullName = request.FullName.Trim(),
                    PhoneNumber = request.PhoneNumber.Trim(),
                    Email = request.Email.Trim(),
                    InterestedProject = request.InterestedProject.Trim(),
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                });
                if (response == null)
                {
                    return Json(responseData.returnData(EResponseCode.EXCEPTION, "Chưa thể xác nhận đăng ký. Vui lòng gọi hotline để được hỗ trợ."));
                }
                if (!response.Status || response.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(response);
                }
                if (response.Data == null || response.Data.SubmissionId <= 0)
                {
                    return Json(responseData.returnData(EResponseCode.EXCEPTION, "Chưa thể xác nhận đăng ký. Vui lòng gọi hotline để được hỗ trợ."));
                }

                return Json(response);
            }
            catch (Exception ex)
            {
                NLogLogger.LogWarning($"Không xác nhận được đăng ký dịch vụ ({ex.GetType().Name}).");
                return Json(responseData.returnData(EResponseCode.EXCEPTION, "Chưa thể xác nhận đăng ký. Vui lòng gọi hotline để được hỗ trợ."));
            }
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(int pageIndex = 1)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest("Trang dịch vụ không hợp lệ.");
            }
            if (pageIndex < 1)
            {
                return BadRequest("Trang dịch vụ không hợp lệ.");
            }
            var request = new ClientRequest.CircusAPIs.ServiceSystemListRequest { PageIndex = pageIndex };
            var model = new ServiceSystemIndexViewModel
            {
                Services = new PagingResponse<ServiceSystemViewModel> { PageIndex = pageIndex, PageSize = request.PageSize }
            };
            try
            {
                var response = await homePageClient.GetServiceSystemContent(request);
                if (response?.Status != true || response.ResponseCode != EResponseCode.SUCCESS.Id || response.Data == null)
                {
                    return View(model);
                }
                var content = response.Data;
                if (content.Banners?.Status == true && content.Banners.ResponseCode == EResponseCode.SUCCESS.Id && content.Banners.Data != null)
                {
                    model.Banners = content.Banners.Data.Where(banner => banner != null && Url.PublicContentUrl(banner.ImageUrl) != null)
                        .OrderBy(banner => banner.Position).Select(banner => new BannerSlideModel
                        {
                            ImageUrl = Url.PublicContentUrl(banner.ImageUrl)!,
                            AltText = string.IsNullOrWhiteSpace(banner.BannerName) ? "Hệ thống dịch vụ Ticket" : banner.BannerName,
                            RedirectUrl = Url.PublicContentUrl(banner.RedirectUrl)
                        }).ToList();
                }
                var services = content.Services;
                if (services?.Status == true && services.ResponseCode == EResponseCode.SUCCESS.Id && services.Data?.Items != null
                    && services.Data.TotalRecords >= 0 && services.Data.PageIndex == pageIndex && services.Data.PageSize == request.PageSize)
                {
                    model.Services.Items = services.Data.Items.Where(service => service != null && service.ServiceId > 0
                        && !string.IsNullOrWhiteSpace(service.Title)).DistinctBy(service => service.ServiceId).Select(MapService).ToList();
                    model.Services.TotalRecords = services.Data.TotalRecords;
                    model.ServicesAvailable = services.Data.Items.Count == 0 || model.Services.Items.Count > 0;
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            return View(model);
        }

        [HttpGet("{slug:minlength(1)}-{id:int:min(1)}", Name = "ServiceSystemDetail")]
        public async Task<IActionResult> Detail(string slug, int id)
        {
            var model = new ServiceSystemDetailViewModel();
            try
            {
                var response = await homePageClient.GetServiceSystemDetail(new ClientRequest.CircusAPIs.ServiceSystemDetailRequest { ServiceId = id });
                if (response?.ResponseCode == EResponseCode.DATA_NOT_FOUND.Id)
                {
                    Response.StatusCode = StatusCodes.Status404NotFound;
                    model.IsNotFound = true;
                    return View(model);
                }
                if (response?.Status != true || response.ResponseCode != EResponseCode.SUCCESS.Id || response.Data == null)
                {
                    Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    return View(model);
                }
                var service = response.Data;
                if (service.ServiceId != id)
                {
                    Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    return View(model);
                }
                if (string.IsNullOrWhiteSpace(service.Title))
                {
                    Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    return View(model);
                }

                var canonicalUrl = Url.ServiceDetail(service.Title, service.ServiceId);
                var requestedUrl = Url.RouteUrl("ServiceSystemDetail", new { slug, id });
                if (!string.Equals(canonicalUrl, requestedUrl, StringComparison.Ordinal))
                {
                    return RedirectPermanent(canonicalUrl);
                }
                model.Service = MapService(service);
                return View(model);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return View(model);
        }

        private ServiceSystemViewModel MapService(ClientResponse.CircusAPIs.SiteServiceModel service)
        {
            var imageUrl = Url.PublicContentUrl(service.Icon);
            string? iconClass = null;
            var icon = service.Icon?.Trim();
            if (imageUrl == null && icon != null && Regex.IsMatch(icon, @"^(?:(?:fa-solid|fas)\s+)?fa-[a-z0-9-]+$"))
            {
                iconClass = icon.StartsWith("fa-solid ", StringComparison.Ordinal) || icon.StartsWith("fas ", StringComparison.Ordinal)
                    ? icon : "fa-solid " + icon;
            }
            var hotline = NormalizePhone(service.Hotline);
            var zalo = NormalizePhone(service.Zalo);
            var description = Url.FormatPublicContent(service.Description);
            var content = Url.FormatPublicContent(service.Content);
            var detailContent = Url.FormatPublicContent(service.DetailContent);
            if (string.Equals(content, detailContent, StringComparison.Ordinal))
            {
                detailContent = string.Empty;
            }
            return new ServiceSystemViewModel
            {
                ServiceId = service.ServiceId,
                Title = service.Title,
                Description = service.Description,
                DescriptionHtml = description,
                Content = content,
                DetailContent = detailContent,
                ImageUrl = imageUrl,
                IconClass = iconClass,
                HotlineUrl = hotline == null ? null : "tel:" + hotline,
                ZaloUrl = zalo == null ? null : "https://zalo.me/" + zalo.TrimStart('+'),
                HasRegister = service.HasRegister
            };
        }

        private static string? NormalizePhone(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }
            if (!Regex.IsMatch(value.Trim(), @"^\+?[0-9 .()-]+$"))
            {
                return null;
            }
            var phone = Regex.Replace(value.Trim(), @"[ .()-]", "");
            return Regex.IsMatch(phone, @"^\+?[0-9]{3,15}$") ? phone : null;
        }
    }
}
