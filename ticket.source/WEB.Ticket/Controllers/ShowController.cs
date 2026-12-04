using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Globalization;
using WEB.Ticket.Helpers;
using WEB.Ticket.Models;

namespace WEB.Ticket.Controllers
{
    [Route("san-pham-nghe-thuat")]
    public class ShowController : Controller
    {
        private readonly IHomePageClient homePageClient;
        private readonly IConfiguration configuration;

        public ShowController(IHomePageClient homePageClient, IConfiguration configuration)
        {
            this.homePageClient = homePageClient;
            this.configuration = configuration;
        }

        [Route("")]
        public async Task<IActionResult> Index(string? keyword = null, int? category = null,
            int? venue = null, int? city = null, string? from = null, string? to = null)
        {
            if (!ModelState.IsValid || category <= 0)
            {
                return BadRequest("Danh mục chương trình không hợp lệ.");
            }
            if (venue <= 0)
            {
                return BadRequest("Rạp không hợp lệ.");
            }
            if (city <= 0)
            {
                return BadRequest("Địa điểm không hợp lệ.");
            }
            var searchKeyword = keyword?.Trim() ?? string.Empty;
            if (searchKeyword.Length > 200)
            {
                searchKeyword = searchKeyword.Substring(0, 200);
            }
            DateTime? fromDate = null;
            DateTime? toDate = null;
            if (DateTime.TryParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedFromDate))
            {
                fromDate = parsedFromDate;
            }
            if (DateTime.TryParseExact(to, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedToDate))
            {
                toDate = parsedToDate;
            }
            if (configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                if (!string.IsNullOrWhiteSpace(from) && !fromDate.HasValue)
                {
                    return BadRequest("Ngày bắt đầu không hợp lệ.");
                }
                if (!string.IsNullOrWhiteSpace(to) && !toDate.HasValue)
                {
                    return BadRequest("Ngày kết thúc không hợp lệ.");
                }
                if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
                {
                    return BadRequest("Ngày kết thúc phải từ ngày bắt đầu trở đi.");
                }
            }
            var request = new ClientRequest.CircusAPIs.HomePageGetShowListActive
            {
                PageIndex = 1,
                CategoryID = category,
                Keyword = searchKeyword,
                ProvinceId = city,
                VenueId = venue,
                FromDate = fromDate,
                ToDate = toDate
            };
            var model = new ShowIndexViewModel
            {
                Keyword = request.Keyword,
                CategoryID = category,
                Venue = venue,
                City = city,
                FromDate = from,
                ToDate = to,
                Shows = new PagingResponse<HomeShowViewModel> { PageIndex = 1, PageSize = request.PageSize }
            };
            var categoriesTask = homePageClient.GetShowCategoryList();
            var locationsTask = homePageClient.GetLocationDropdown();
            var venuesTask = homePageClient.GetVenueDropdown(new ClientRequest.CircusAPIs.HomePageGetVenueDropdown { ProvinceId = city });
            try
            {
                var catalogue = await PublicShowCatalogue.ReadAllAsync(homePageClient, request, HttpContext.RequestAborted);
                if (catalogue != null)
                {
                    var shows = catalogue.Items;
                    var local = configuration.GetValue<bool>("Ticket:Local:Enabled");
                    using var detailSlots = new SemaphoreSlim(4);
                    async Task<DataResponsive<ClientResponse.CircusAPIs.HomePageShowDetailModel>> LoadDetail(int showId)
                    {
                        if (!local)
                        {
                            return await homePageClient.GetShowDetail(new ClientRequest.CircusAPIs.HomePageGetShowDetail { ShowID = showId });
                        }

                        await detailSlots.WaitAsync(HttpContext.RequestAborted);
                        try
                        {
                            return await homePageClient.GetShowDetail(new ClientRequest.CircusAPIs.HomePageGetShowDetail { ShowID = showId });
                        }
                        catch (Exception ex) when (!HttpContext.RequestAborted.IsCancellationRequested)
                        {
                            NLogLogger.PublishException(ex);
                            return new DataResponsive<ClientResponse.CircusAPIs.HomePageShowDetailModel>().returnData(EResponseCode.EXCEPTION);
                        }
                        finally
                        {
                            detailSlots.Release();
                        }
                    }
                    var detailTasks = new Dictionary<int, Task<DataResponsive<ClientResponse.CircusAPIs.HomePageShowDetailModel>>>();
                    foreach (var show in shows)
                    {
                        detailTasks[show.ShowID] = LoadDetail(show.ShowID);
                    }
                    await Task.WhenAll(detailTasks.Values);
                    foreach (var show in shows)
                    {
                        ClientResponse.CircusAPIs.HomePageShowDetailModel? detail = null;
                        var detailResponse = await detailTasks[show.ShowID];
                        if (detailResponse?.Status == true && detailResponse.ResponseCode == EResponseCode.SUCCESS.Id
                            && detailResponse.Data?.ShowID == show.ShowID)
                        {
                            detail = detailResponse.Data;
                        }

                        model.Shows.Items.Add(new HomeShowViewModel
                        {
                            ShowID = show.ShowID,
                            ShowName = show.ShowName,
                            ShortDescription = show.ShortDescription,
                            ImageUrl = Url.PublicContentUrl(show.AvatarUrl) ?? Url.PublicContentUrl(show.PosterUrl),
                            Duration = show.Duration,
                            NearestScheduleTime = show.NextShowTime,
                            MinPrice = show.MinPrice,
                            IsOpenSale = detail?.CanBook == true,
                            StatusLabel = string.IsNullOrWhiteSpace(detail?.ScheduleStatusLabel)
                                ? "Chưa tải được lịch diễn" : detail.ScheduleStatusLabel,
                            VenueName = string.IsNullOrWhiteSpace(show.VenueName) ? detail?.NearestHallName : show.VenueName,
                            TrailerUrl = Url.PublicContentUrl(detail?.TrailerUrl)
                        });
                    }
                    model.Shows.TotalRecords = catalogue.TotalRecords;
                    model.ShowsAvailable = catalogue.TotalRecords == 0 || model.Shows.Items.Count > 0;
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            try
            {
                var response = await categoriesTask;
                if (response?.Status == true && response.ResponseCode == EResponseCode.SUCCESS.Id && response.Data != null)
                {
                    model.Categories = response.Data.Where(item => item != null && item.CategoryID > 0
                        && !string.IsNullOrWhiteSpace(item.CategoryName)).DistinctBy(item => item.CategoryID).ToList();
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            try
            {
                var response = await locationsTask;
                if (response?.Status == true && response.ResponseCode == EResponseCode.SUCCESS.Id && response.Data != null)
                {
                    model.Locations = response.Data.Where(item => item != null && item.ProvinceId > 0
                        && !string.IsNullOrWhiteSpace(item.ProvinceName)).DistinctBy(item => item.ProvinceId).ToList();
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            try
            {
                var response = await venuesTask;
                if (response?.Status == true && response.ResponseCode == EResponseCode.SUCCESS.Id && response.Data != null)
                {
                    model.Venues = response.Data.Where(item => item != null && item.VenueID > 0
                        && !string.IsNullOrWhiteSpace(item.VenueName)).DistinctBy(item => item.VenueID).ToList();
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            return View(model);
        }

        [HttpPost]
        [Route("get-venues")]
        public async Task<IActionResult> GetVenues([FromBody] ClientRequest.CircusAPIs.HomePageGetVenueDropdown request)
        {
            if (request == null)
            {
                return Json(new DataResponsive<List<ClientResponse.CircusAPIs.HomePageVenueDropdownModel>>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
            }
            var result = await homePageClient.GetVenueDropdown(request);
            return Json(result);
        }

        [HttpPost]
        [Route("get-schedule-calendar")]
        public async Task<IActionResult> GetScheduleCalendar([FromBody] APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.HomePageGetScheduleCalendar request)
        {
            if (configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                if (!ModelState.IsValid || request == null)
                {
                    return BadRequest("Thông tin lịch diễn không hợp lệ.");
                }
                if (request.Year < 2000 || request.Year > 2200)
                {
                    return BadRequest("Năm tra cứu không hợp lệ.");
                }
                if (request.Month < 1 || request.Month > 12)
                {
                    return BadRequest("Tháng tra cứu không hợp lệ.");
                }
            }
            request.ShowID = null;
            var result = await homePageClient.GetScheduleCalendar(request);
            var data = result.Data?.Select(x => new
            {
                x.ScheduleId,
                x.ShowID,
                x.ShowName,
                x.PosterUrl,
                x.AvatarUrl,
                x.StartTime,
                x.EndTime,
                x.OpenSaleTime,
                x.CloseSaleTime,
                x.AvailableSeats,
                x.MinPrice,
                x.Duration,
                BookingUrl = Url.ShowBooking(x.ShowName, x.ShowID, step: 2, scheduleId: x.ScheduleId)
            }).ToList();

            return Json(new
            {
                result.ResponseCode,
                result.Description,
                result.Extend,
                result.Status,
                Data = data
            });
        }

        [HttpGet("{slug:minlength(1)}-{id:int:min(1)}", Name = "ShowDetail")]
        public async Task<IActionResult> Details(string slug, int id)
        {
            var model = new ShowDetailViewModel();
            try
            {
                var response = await homePageClient.GetShowDetail(new ClientRequest.CircusAPIs.HomePageGetShowDetail { ShowID = id });
                if (response?.ResponseCode == EResponseCode.DATA_NOT_FOUND.Id || response?.ResponseCode == EResponseCode.FAIL.Id)
                {
                    Response.StatusCode = StatusCodes.Status404NotFound;
                    model.IsNotFound = true;
                    return View(model);
                }
                if (response?.Status == true && response.ResponseCode == EResponseCode.SUCCESS.Id
                    && response.Data?.ShowID == id && !string.IsNullOrWhiteSpace(response.Data.ShowName))
                {
                    var show = response.Data;
                    var canonicalUrl = Url.ShowDetail(show.ShowName, show.ShowID);
                    var requestedUrl = Url.RouteUrl("ShowDetail", new { slug, id });
                    if (!string.Equals(canonicalUrl, requestedUrl, StringComparison.Ordinal))
                    {
                        return RedirectPermanent(canonicalUrl);
                    }
                    model.Show = show;
                    model.DescriptionHtml = Url.SanitizePublicHtml(show.Description);
                    model.ImageUrl = Url.PublicContentUrl(show.PosterUrl) ?? Url.PublicContentUrl(show.AvatarUrl);
                    model.AvatarImageUrl = Url.PublicContentUrl(show.AvatarUrl) ?? model.ImageUrl;
                    model.TrailerUrl = Url.PublicContentUrl(show.TrailerUrl);
                    model.GalleryImages = (show.GalleryData ?? [])
                        .Select(image => Url.PublicContentUrl(image))
                        .Where(image => !string.IsNullOrWhiteSpace(image))
                        .Select(image => image!).Distinct(StringComparer.Ordinal).ToList();
                    return View(model);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return View(model);
        }

        [HttpGet("bay-chim-thien-nga", Name = "StaticShowDetail")]
        public IActionResult PreviousStaticDetail()
        {
            return RedirectToActionPermanent(nameof(Index));
        }
    }
}
