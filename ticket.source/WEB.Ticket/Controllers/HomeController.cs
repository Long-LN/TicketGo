using APIClient.TicketAPIs.HomePage.APIClient;
using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Identity.WebTicket;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Lib.Utils.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Model.HomePage;
using Newtonsoft.Json;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Web;
using Microsoft.Extensions.Configuration;
using WEB.Ticket.Helpers;
using WEB.Ticket.Models;

namespace WEB.Ticket.Controllers
{
    public class HomeController : Controller
    {
        private readonly IUserClient userClient;
        private readonly IHomePageClient _homePageClient;

        public HomeController(IUserClient userClient, IHomePageClient homePageClient)
        {
            this.userClient = userClient;
            _homePageClient = homePageClient;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitConsultation([Bind("FullName,PhoneNumber,InterestedProject")] HomePageSubmitConsultationRequestData request, [FromForm] string? email = null)
        {
            var local = Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") == true;
            if (local)
            {
                request.Email = email?.Trim();
                if (string.IsNullOrEmpty(request.Email) || request.Email.Length > 100 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(request.Email))
                {
                    ModelState.AddModelError(nameof(request.Email), "Vui lòng nhập email hợp lệ, tối đa 100 ký tự.");
                }
            }
            if (!ModelState.IsValid)
            {
                return new ValidationFailedResult(ModelState);
            }

            var responseData = new DataResponsive<ClientResponse.CircusAPIs.HomePageConsultationModel>();
            try
            {
                var response = await _homePageClient.SubmitConsultation(new ClientRequest.CircusAPIs.HomePageSubmitConsultation
                {
                    FullName = request.FullName.Trim(),
                    PhoneNumber = request.PhoneNumber.Trim(),
                    Email = local ? request.Email : null,
                    InterestedProject = request.InterestedProject?.Trim(),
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
                NLogLogger.LogWarning($"Không xác nhận được đăng ký tư vấn ({ex.GetType().Name}).");
                return Json(responseData.returnData(EResponseCode.EXCEPTION, "Chưa thể xác nhận đăng ký. Vui lòng gọi hotline để được hỗ trợ."));
            }
        }

        [HttpGet("lien-he")]
        public IActionResult Contact() => LocalRedirectPermanent("~/#lien-he-tu-van");

        [HttpGet("dang-ky-dao-tao")]
        public IActionResult Training()
        {
            if (Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") != true) return NotFound();
            Response.Headers.CacheControl = "no-store";
            return View(new HomePageSubmitTrainingRequestData());
        }

        [HttpPost]
        public async Task<IActionResult> SubmitTraining([Bind("FullName,PhoneNumber,Email,InterestedCourse,Message")] HomePageSubmitTrainingRequestData request)
        {
            if (Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") != true) return NotFound();
            Response.Headers.CacheControl = "no-store";
            try
            {
                await HttpContext.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(HttpContext);
            }
            catch (AntiforgeryValidationException)
            {
                return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Phiên gửi biểu mẫu không hợp lệ. Vui lòng tải lại trang."));
            }
            if (!ModelState.IsValid) return new ValidationFailedResult(ModelState);
            try
            {
                var result = await _homePageClient.SubmitTraining(new ClientRequest.CircusAPIs.HomePageSubmitTraining
                {
                    FullName = request.FullName.Trim(), PhoneNumber = request.PhoneNumber.Trim(), Email = request.Email.Trim(),
                    InterestedCourse = request.InterestedCourse?.Trim(), Message = request.Message?.Trim()
                });
                if (result != null && (!result.Status || result.ResponseCode != EResponseCode.SUCCESS.Id || result.Data?.SubmissionId > 0))
                    return Json(result);
            }
            catch (Exception ex)
            {
                NLogLogger.LogWarning($"Không xác nhận được đăng ký đào tạo ({ex.GetType().Name}).");
            }
            return Json(new DataResponsive<ClientResponse.CircusAPIs.HomePageConsultationModel>().returnData(
                EResponseCode.EXCEPTION, "Chưa thể xác nhận đăng ký. Vui lòng liên hệ để được hỗ trợ trước khi gửi lại."));
        }

        public async Task<IActionResult> Index()
        {
            var model = new HomeIndexViewModel();
            var bannersTask = ReadHomeListAsync(_homePageClient.GetActiveBanners);
            var showsTask = LoadHomeShowsAsync(model);
            var locationsTask = ReadHomeListAsync(_homePageClient.GetLocationDropdown);
            var sponsorsTask = ReadHomeListAsync(_homePageClient.GetSponsors);
            var newsTask = ReadHomeListAsync(() => _homePageClient.GetLatestNews(
                new ClientRequest.CircusAPIs.HomePageGetLatestNews { Limit = 3 }));

            var banners = await bannersTask;
            model.BannersAvailable = banners != null;
            model.Banners = (banners ?? []).Where(banner => banner != null
                && (string.IsNullOrWhiteSpace(banner.BannerType)
                    || string.Equals(banner.BannerType, "IMAGE", StringComparison.OrdinalIgnoreCase)))
                .OrderBy(banner => banner.Position)
                .Select(banner => new BannerSlideModel
                {
                    ImageUrl = Url.PublicContentUrl(banner.ImageUrl) ?? Url.Content("~/images/home/media-placeholder.svg"),
                    AltText = string.IsNullOrWhiteSpace(banner.Title) ? "Banner sự kiện Ticket" : banner.Title,
                    Title = banner.Title,
                    Slogan = banner.Slogan,
                    Description = banner.Description,
                    ButtonText = banner.ButtonText,
                    ButtonUrl = Url.PublicContentUrl(banner.ButtonUrl),
                    BannerShape = banner.BannerShape,
                    PatternImageUrl = Url.PublicContentUrl(banner.PatternImageUrl),
                    RedirectUrl = Url.PublicContentUrl(banner.RedirectUrl)
                }).ToList();

            var locations = await locationsTask;
            model.LocationsAvailable = locations != null;
            string[] featuredCities = ["Hà Nội", "TP. Hồ Chí Minh", "Hải Phòng", "Đà Nẵng"];
            var publicLocations = (locations ?? []).Where(location => location?.ProvinceId > 0
                && !string.IsNullOrWhiteSpace(location.ProvinceName)).DistinctBy(location => location.ProvinceId).ToList();
            var featuredLocations = featuredCities
                .Select(city => publicLocations.FirstOrDefault(location => string.Equals(location.ProvinceName.Trim(),
                    city, StringComparison.OrdinalIgnoreCase) || string.Equals(location.RawProvinceName?.Trim(),
                    city, StringComparison.OrdinalIgnoreCase)))
                .OfType<ClientResponse.CircusAPIs.HomePageLocationDropdownModel>().ToList();
            model.Locations.AddRange((featuredLocations.Count > 0 ? featuredLocations : publicLocations.Take(4))
                .Select(location => new HomeLocationViewModel(location.ProvinceId!.Value, location.ProvinceName)));

            var sponsors = await sponsorsTask;
            model.SponsorsAvailable = sponsors != null;
            model.Sponsors.AddRange((sponsors ?? []).Where(sponsor => sponsor?.SponsorID > 0
                && !string.IsNullOrWhiteSpace(sponsor.SponsorName)).DistinctBy(sponsor => sponsor.SponsorID)
                .Select(sponsor => new HomeSponsorViewModel(sponsor.SponsorName, Url.PublicContentUrl(sponsor.LogoUrl))));

            var news = await newsTask;
            model.NewsAvailable = news != null;
            model.News.AddRange((news ?? []).Where(article => article?.ArticleID > 0
                && !string.IsNullOrWhiteSpace(article.Title)).DistinctBy(article => article.ArticleID).Take(3)
                .Select(article => new HomeNewsViewModel
                {
                    ArticleID = article.ArticleID,
                    Title = article.Title,
                    Description = article.Description,
                    ImageUrl = Url.PublicContentUrl(article.ThumbnailUrl),
                    PublishedAt = article.PublishedAt
                }));

            await showsTask;
            return View(model);
        }

        private async Task LoadHomeShowsAsync(HomeIndexViewModel model)
        {
            var categories = await ReadHomeListAsync(_homePageClient.GetShowCategoryList);
            model.CategoriesAvailable = categories != null;
            if (categories == null)
            {
                return;
            }

            var categoryNames = HttpContext.RequestServices.GetRequiredService<IConfiguration>()
                .GetSection("Ticket:HomePage:CategoryNames").Get<string[]>()
                ?? ["Âm nhạc", "Sân khấu và nghệ thuật", "Fan Meeting"];
            var selectedCategories = categoryNames.Select(name => categories.FirstOrDefault(category =>
                    category?.CategoryID > 0 && string.Equals(category.CategoryName?.Trim(), name,
                        StringComparison.OrdinalIgnoreCase)))
                .OfType<ClientResponse.CircusAPIs.HomePageShowCategoryModel>()
                .DistinctBy(category => category.CategoryID).Take(3).ToList();

            async Task<PagingResponse<ClientResponse.CircusAPIs.HomePageShowActiveModel>?> ReadCategoryAsync(int categoryId)
            {
                try
                {
                    return await PublicShowCatalogue.ReadAllAsync(_homePageClient,
                        new ClientRequest.CircusAPIs.HomePageGetShowListActive { CategoryID = categoryId, Keyword = string.Empty },
                        HttpContext.RequestAborted);
                }
                catch (Exception ex) when (!HttpContext.RequestAborted.IsCancellationRequested)
                {
                    NLogLogger.PublishException(ex);
                    return null;
                }
            }

            var categoryShows = await Task.WhenAll(selectedCategories.Select(category => ReadCategoryAsync(category.CategoryID)));
            var showIds = categoryShows.OfType<PagingResponse<ClientResponse.CircusAPIs.HomePageShowActiveModel>>()
                .SelectMany(page => page.Items).Select(show => show.ShowID).Distinct();
            var details = new ConcurrentDictionary<int, ClientResponse.CircusAPIs.HomePageShowDetailModel>();
            await Parallel.ForEachAsync(showIds, new ParallelOptions
            {
                MaxDegreeOfParallelism = 4,
                CancellationToken = HttpContext.RequestAborted
            }, async (showId, cancellationToken) =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var response = await _homePageClient.GetShowDetail(
                        new ClientRequest.CircusAPIs.HomePageGetShowDetail { ShowID = showId });
                    if (response?.Status == true && response.ResponseCode == EResponseCode.SUCCESS.Id
                        && response.Data?.ShowID == showId)
                    {
                        details.TryAdd(showId, response.Data);
                    }
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    NLogLogger.PublishException(ex);
                }
            });

            for (var index = 0; index < selectedCategories.Count; index++)
            {
                var category = selectedCategories[index];
                var page = categoryShows[index];
                var cards = (page?.Items ?? []).Select(show =>
                {
                    details.TryGetValue(show.ShowID, out var detail);
                    return new HomeShowViewModel
                    {
                        ShowID = show.ShowID,
                        ShowName = show.ShowName,
                        ShortDescription = show.ShortDescription,
                        Duration = show.Duration,
                        ImageUrl = Url.PublicContentUrl(show.PosterUrl) ?? Url.PublicContentUrl(show.AvatarUrl),
                        NearestScheduleTime = show.NextShowTime,
                        VenueName = string.IsNullOrWhiteSpace(show.VenueName) ? detail?.NearestHallName : show.VenueName,
                        IsOpenSale = detail?.CanBook == true,
                        StatusLabel = string.IsNullOrWhiteSpace(detail?.ScheduleStatusLabel)
                            ? "Chưa tải được lịch diễn" : detail.ScheduleStatusLabel
                    };
                }).OrderByDescending(show => show.IsOpenSale).ThenBy(show => show.NearestScheduleTime ?? DateTime.MaxValue)
                    .ThenBy(show => show.ShowID).ToList();
                model.ShowSections.Add(new HomeShowSectionViewModel(category.CategoryID, category.CategoryName, cards,
                    page != null && (page.TotalRecords == 0 || cards.Count > 0)));
            }
        }

        private async Task<List<T>?> ReadHomeListAsync<T>(Func<Task<DataResponsive<List<T>>>> read)
        {
            try
            {
                var response = await read();
                return response?.Status == true && response.ResponseCode == EResponseCode.SUCCESS.Id ? response.Data : null;
            }
            catch (Exception ex) when (!HttpContext.RequestAborted.IsCancellationRequested)
            {
                NLogLogger.PublishException(ex);
                return null;
            }
        }

        [Route("ve-chung-toi")]
        public async Task<IActionResult> About()
        {
            var model = new AboutViewModel { Local = Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") == true };
            var sectors = _homePageClient.GetBusinessSectors();
            var staffs = _homePageClient.GetStaffs();
            var capabilities = _homePageClient.GetSiteCapabilities();
            var about = model.Local ? _homePageClient.GetAbout(HttpContext.RequestAborted) : null;
            try
            {
                var result = await sectors;
                model.SectorsAvailable = result?.Status == true && result.ResponseCode == EResponseCode.SUCCESS.Id && result.Data != null;
                if (model.SectorsAvailable) model.Sectors = result!.Data;
            }
            catch (Exception ex) { NLogLogger.LogWarning($"Không tải được lĩnh vực ({ex.GetType().Name})."); }
            try
            {
                var result = await staffs;
                model.StaffsAvailable = result?.Status == true && result.ResponseCode == EResponseCode.SUCCESS.Id && result.Data != null;
                if (model.StaffsAvailable) model.Staffs = result!.Data;
            }
            catch (Exception ex) { NLogLogger.LogWarning($"Không tải được nhân sự ({ex.GetType().Name})."); }
            try
            {
                var result = await capabilities;
                model.CapabilitiesAvailable = result?.Status == true && result.ResponseCode == EResponseCode.SUCCESS.Id && result.Data != null;
                if (model.CapabilitiesAvailable) model.Capabilities = result!.Data;
            }
            catch (Exception ex) { NLogLogger.LogWarning($"Không tải được năng lực ({ex.GetType().Name})."); }
            if (about != null)
            {
                try
                {
                    var result = await about;
                    model.ContentAvailable = result?.Status == true && result.ResponseCode == EResponseCode.SUCCESS.Id && result.Data != null;
                    if (model.ContentAvailable) model.ContentHtml = Url.SanitizePublicHtml(result!.Data.ContentHTML);
                }
                catch (Exception ex) { NLogLogger.LogWarning($"Không tải được giới thiệu ({ex.GetType().Name})."); }
            }
            return View(model);
        }

        [Route("dang-nhap")]
        public IActionResult FormLogin(string returnUrl = "/")
        {
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                var target = Url.IsLocalUrl(returnUrl) ? returnUrl : "/";
                var targetPath = target.Split('?', '#')[0].TrimStart('~').TrimEnd('/');
                if (targetPath.Equals("/dang-nhap", StringComparison.OrdinalIgnoreCase))
                {
                    target = "/";
                    targetPath = "";
                }
                if (User.Identity?.IsAuthenticated == true)
                {
                    return LocalRedirect(target);
                }
                HttpContext.Session.SetString("returnUrl", target);
                var isAccountPage = targetPath.Equals("/thong-tin-tai-khoan", StringComparison.OrdinalIgnoreCase)
                    || targetPath.Equals("/doi-mat-khau", StringComparison.OrdinalIgnoreCase)
                    || targetPath.Equals("/ve-cua-toi", StringComparison.OrdinalIgnoreCase)
                    || targetPath.StartsWith("/ve-cua-toi/", StringComparison.OrdinalIgnoreCase);
                var loginPage = isAccountPage ? "/" : target;
                return LocalRedirect(Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(loginPage, "openLogin", "1"));
            }
            _ = IdentityHelper.RemoveAuthen();
            Identity.WebTicket.AppContext.Current.Session.Clear();
            foreach (string cookie in Identity.WebTicket.AppContext.Current.Request.Cookies.Keys)
            {
                Identity.WebTicket.AppContext.Current.Response.Cookies.Delete(cookie);
            }
            if (!Url.IsLocalUrl(returnUrl) || returnUrl == "/dang-nhap")
            {
                returnUrl = "/";
            }
            Identity.WebTicket.AppContext.Current.Session.SetString("returnUrl", returnUrl);
            var redirectTarget = returnUrl.Contains("?") ? $"{returnUrl}&openLogin=1" : $"{returnUrl}?openLogin=1";
            return Redirect(redirectTarget);
        }

        [Route("dang-ky")]
        public IActionResult Register()
        {
            return Redirect("/?openRegister=1");
        }

        [HttpPost]
        public async Task<IActionResult> Register(string name, string phone, string email, string password, DateOnly? dob, byte? gender, string otp, int step = 1, string sign = "", string requestID = "")
        {
            var requestData = new APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.UserRegister
            {
                Fullname = name?.Trim() ?? string.Empty,
                Phone = phone?.Trim() ?? string.Empty,
                Email = email?.Trim() ?? string.Empty,
                PasswordHash = password ?? string.Empty,
                DoB = dob.HasValue ? dob.Value.ToDateTime(new TimeOnly(0, 0)) : (DateTime?)null,
                Gender = gender ?? 0,
                OTPCode = otp?.Trim() ?? string.Empty,
                Step = step,
                Sign = sign ?? string.Empty,
                RequestID = requestID ?? string.Empty
            };

            var response = await userClient.Register(requestData);
            return Json(response);
        }
        [HttpPost]
        public async Task<IActionResult> Login(string username, string password, string recaptchaToken)
        {
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                Response.Headers.CacheControl = "no-store";
                try
                {
                    await HttpContext.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(HttpContext);
                }
                catch (AntiforgeryValidationException)
                {
                    return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Phiên gửi biểu mẫu không hợp lệ. Vui lòng tải lại trang."));
                }
                var localClient = HttpContext.RequestServices.GetRequiredService<ILocalCustomerClient>();
                var result = await localClient.LoginAsync(new LocalCustomerLoginRequest { Username = username, Password = password }, HttpContext.RequestAborted);
                if (result.StatusCode != 200 || !result.Result.Status || result.Result.Data == null)
                {
                    // The backend login envelope contains credentials on success; never forward it.
                    return StatusCode(result.StatusCode, new DataResponsive().returnData(result.Result.ResponseCode, result.Result.Description));
                }
                var account = result.Result.Data;
                var identity = new ClaimsIdentity([
                    new Claim(ClaimTypes.NameIdentifier, account.UserId.ToString(CultureInfo.InvariantCulture)),
                    new Claim("UserData", JsonConvert.SerializeObject(new UserAuthenticateInfo
                    {
                        UserId = account.UserId, Fullname = account.Fullname, Email = account.Email, Phone = account.Phone,
                        ShortAccessToken = account.ShortAccessToken, RefreshToken = string.Empty
                    }))], "cookieLogin");
                var principal = new ClaimsPrincipal(identity);
                await HttpContext.SignInAsync("LoginAuthen", principal, new AuthenticationProperties
                {
                    IsPersistent = true, AllowRefresh = false, ExpiresUtc = new DateTimeOffset(account.ExpiresAtUtc)
                });
                HttpContext.User = principal;
                var target = HttpContext.Session.GetString("returnUrl");
                HttpContext.Session.Remove("returnUrl");
                var response = new DataResponsive<LocalCustomerProfile>().returnData(new LocalCustomerProfile
                {
                    UserId = account.UserId, Fullname = account.Fullname, Email = account.Email, Phone = account.Phone,
                    MaxTicketPerOrder = account.MaxTicketPerOrder, ExpiresAtUtc = account.ExpiresAtUtc
                }, EResponseCode.SUCCESS);
                response.Extend = Url.IsLocalUrl(target) ? target : "/";
                return Json(response);
            }
            username = username?.Trim() ?? string.Empty;
            bool isPhone = Regex.IsMatch(username, @"^0\d{9}$");
            bool isEmail = Regex.IsMatch(username, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
            if (!isPhone && !isEmail)
            {
                return Json(new { Status = false, ResponseCode = -1, Description = "Vui lòng nhập số điện thoại hoặc email hợp lệ." });
            }

            var isCaptchaValid = await WEB.Ticket.Helpers.ReCaptchaHelper.VerifyToken(recaptchaToken);
            if (!isCaptchaValid)
            {
                return Json(new { Status = false, ResponseCode = -1, Description = "Xác thực reCAPTCHA không thành công. Vui lòng thử lại!" });
            }

            var resAuthen = await userClient.Authenticate(new APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.UserAuthenticate()
            {
                Username = username,
                PasswordHash = Encrypt.MD5(password),
                DeviceDetail = IdentityHelper.DeviceDetail()
            });
            // API hiện tại dùng -34 cho cả lỗi số điện thoại và tài khoản chưa xác thực.
            if (!resAuthen.Status && (resAuthen.ResponseCode == EResponseCode.ACCOUNT_NOT_VERIFY_EMAIL.Id
                || (resAuthen.ResponseCode == EResponseCode.MOBILE_INVALID.Id
                    && string.Equals(resAuthen.Description?.Trim(), "Tài khoản chưa được xác thực. Vui lòng kiểm tra Email!", StringComparison.OrdinalIgnoreCase))))
            {
                return Json(new
                {
                    Status = false,
                    Data = (object?)null,
                    resAuthen.ResponseCode,
                    resAuthen.Description,
                    resAuthen.Extend,
                    RequiresEmailVerification = true
                });
            }
            if (resAuthen.Status)
            {
                var user = resAuthen.Data;
                var m_Users = new Model.HomePage.UserAuthenticateInfo
                {
                    UserId = user.UserId,
                    Email = user.Email,
                    Fullname = user.Fullname,
                    Phone = user.Phone,
                    RefreshToken = user.RefreshToken,
                    ShortAccessToken = user.ShortAccessToken,

                };
                IdentityHelper.SetSessionValue(m_Users);
                IdentityHelper.SetAuthen(m_Users).Wait();


                var UrlRedirect = Identity.WebTicket.AppContext.Current.Session.GetString("returnUrl") == null
                    ? "/"
                    : HttpUtility.UrlDecode(Identity.WebTicket.AppContext.Current.Session.GetString("returnUrl"));
                resAuthen.Extend = UrlRedirect;
            }
            return Json(resAuthen);
        }
        [Route("dang-xuat")]
        public async Task<IActionResult> Logout()
        {
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                Response.Headers.CacheControl = "no-store";
                if (!HttpMethods.IsPost(Request.Method))
                {
                    Response.Headers.Allow = "POST";
                    return StatusCode(405);
                }
                try
                {
                    await HttpContext.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(HttpContext);
                }
                catch (AntiforgeryValidationException)
                {
                    return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
                }
                if (User.Identity?.IsAuthenticated == true)
                {
                    var localClient = HttpContext.RequestServices.GetRequiredService<ILocalCustomerClient>();
                    var revoked = await localClient.LogoutAsync(IdentityHelper.CurrentAccount.ShortAccessToken, HttpContext.RequestAborted);
                    if (revoked.StatusCode != 200 || !revoked.Result.Status)
                    {
                        return StatusCode(revoked.StatusCode, new DataResponsive().returnData(revoked.Result.ResponseCode, revoked.Result.Description));
                    }
                }
                await HttpContext.SignOutAsync("LoginAuthen");
                HttpContext.Session.Clear();
                if (HttpContext.Items.ContainsKey("LocalCustomerSessionUnavailable"))
                {
                    return StatusCode(503, new DataResponsive().returnData(EResponseCode.EXCEPTION, "Chưa xác nhận được đăng xuất."));
                }
                return Redirect("/");
            }
            var path = Identity.WebTicket.AppContext.Current.Request.Path;
            IdentityHelper.RemoveAuthen().Wait();
            var cookieOptions = new CookieOptions
            {
                Expires = DateTime.Now.AddDays(-1),
                Secure = true,
                HttpOnly = true,
                Path = "/"
            };
            foreach (string cookie in Request.Cookies.Keys)
            {
                Identity.WebTicket.AppContext.Current.Response.Cookies.Delete(cookie, cookieOptions);
            }
            Identity.WebTicket.AppContext.Current.Session.Clear();
            return Redirect("/");
        }

        [Route("not-found")]
        public IActionResult NotFound404()
        {
            NLogLogger.LogInfo("Không tìm thấy trang liên kết.");
            return RedirectToAction("Index");
        }

        [Route("forbidden")]
        public IActionResult Forbidden403()
        {
            return View();
        }

        [Route("error")]
        public IActionResult Error500()
        {
            return View();
        }

        [Route("gioi-thieu")]
        public async Task<IActionResult> Introduce()
        {
            var res = await _homePageClient.GetNewsList(new ClientRequest.CircusAPIs.HomePageGetNewsList
            {
                PageIndex = 1,
                PageSize = 1,
                CategoryID = int.Parse(Config.GetAppsetting("IntroduceCategoryID", "6"))
            });
            var id = res?.Data.Items.FirstOrDefault()?.ArticleID ?? 0;
            if (id <= 0)
            {
                return RedirectToAction("Index");
            }
            var resDetail = await _homePageClient.GetNewsById(new ClientRequest.CircusAPIs.HomePageGetNewsById
            {
                ArticleID = id
            });

            if (resDetail == null || resDetail.ResponseCode <= 0 || resDetail.Data == null || resDetail.Data.Article == null)
            {
                return RedirectToAction("Index");
            }

            return View(resDetail.Data);
        }

        [Route("chinh-sach")]
        public async Task<IActionResult> Policy()
        {
            var res = await _homePageClient.GetNewsList(new ClientRequest.CircusAPIs.HomePageGetNewsList
            {
                PageIndex = 1,
                PageSize = 1,
                CategoryID = int.Parse(Config.GetAppsetting("PolicyCategoryID", "10"))
            });
            var id = res?.Data.Items.FirstOrDefault()?.ArticleID ?? 0;
            if (id <= 0)
            {
                return RedirectToAction("Index");
            }
            var resDetail = await _homePageClient.GetNewsById(new ClientRequest.CircusAPIs.HomePageGetNewsById
            {
                ArticleID = id
            });

            if (resDetail == null || resDetail.ResponseCode <= 0 || resDetail.Data == null || resDetail.Data.Article == null)
            {
                return RedirectToAction("Index");
            }

            return View(resDetail.Data);
        }

        [Route("ticket")]
        public async Task<IActionResult> Ticket(string id)
        {
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                Response.Headers.CacheControl = "no-store";
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Chức năng nhận vé qua liên kết chưa sẵn sàng trong chế độ local.");
            }
            if (!Guid.TryParse(id, out var orderToken))
            {
                return RedirectToAction("NotFound404");
            }

            // Gọi 1 API duy nhất lấy full thông tin đơn hàng + danh sách vé
            var response = await _homePageClient.GetOrderFullDetail(new ClientRequest.CircusAPIs.HomePageGetOrderFullDetail
            {
                OrderToken = orderToken
            });

            if (response.ResponseCode > 0 && response.Data != null)
            {
                ViewBag.Order = response.Data.Order;
                ViewBag.TicketDetails = response.Data.Tickets;
            }

            return View();
        }

        #region Quên mật khẩu

        /// <summary>
        /// Step 1: Hiển thị form nhập số điện thoại
        /// </summary>
        [Route("quen-mat-khau")]
        public IActionResult ForgotPassword()
        {
            return Redirect("/?accountModal=forgot");
        }

        /// <summary>
        /// Step 1 POST: Gửi yêu cầu quên mật khẩu
        /// </summary>
        [HttpPost]
        [Route("quen-mat-khau")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.Identifier))
            {
                return Json(new { success = false, message = "Vui lòng nhập số điện thoại hoặc email." });
            }

            var identifier = model.Identifier.Trim();
            var resetMethod = UserForgotPasswordMethod.SMS;

            if (identifier.Contains("@"))
            {
                if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(identifier))
                {
                    return Json(new { success = false, message = "Định dạng email không hợp lệ." });
                }
                resetMethod = UserForgotPasswordMethod.EMAIL;
            }
            else
            {
                if (!Regex.IsMatch(identifier, @"^0\d{9}$"))
                {
                    return Json(new { success = false, message = "Số điện thoại hoặc email không hợp lệ." });
                }
                resetMethod = UserForgotPasswordMethod.SMS;
            }

            var request = new ClientRequest.CircusAPIs.UserForgotPassword
            {
                AccountName = identifier,
                SecudeCode = "", // Gui rong de yeu cau gui OTP qua so dien thoai.
                ResetMethod = resetMethod
            };

            var response = await userClient.ForgotPassword(request);

            if (resetMethod == UserForgotPasswordMethod.SMS && response.ResponseCode == EResponseCode.ACCOUNT_NEED_VERIFICATION_CODE.Id)
            {
                // Lưu AccountName vào TempData để sử dụng ở bước VerifyOTP
                TempData["ForgotPassword_AccountName"] = identifier;
                // Mask SĐT để hiển thị trên giao diện OTP
                var maskedPhone = MaskPhoneNumber(identifier);
                TempData["ForgotPassword_MaskedPhone"] = maskedPhone;

                return Json(new { success = true, method = "SMS", redirectUrl = Url.Action("VerifyOTP", "Home") });
            }
            else if (resetMethod == UserForgotPasswordMethod.EMAIL && response.ResponseCode == EResponseCode.SUCCESS.Id)
            {
                return Json(new { success = true, method = "EMAIL" });
            }

            return Json(new { success = false, message = response?.Description ?? "Có lỗi xảy ra, vui lòng thử lại." });
        }

        /// <summary>
        /// Step 2 SMS: Hiển thị form nhập OTP
        /// </summary>
        [Route("xac-thuc-otp")]
        public IActionResult VerifyOTP()
        {
            return Redirect("/?accountModal=forgot-otp");
        }

        /// <summary>
        /// Step 2 SMS POST: Xác thực OTP
        /// </summary>
        [HttpPost]
        [Route("xac-thuc-otp")]
        public async Task<IActionResult> VerifyOTP([FromBody] VerifyOTPRequest model)
        {
            var accountName = TempData["ForgotPassword_AccountName"]?.ToString();

            if (string.IsNullOrEmpty(accountName))
            {
                return Json(new { success = false, message = "Phiên làm việc đã hết hạn. Vui lòng thực hiện lại." });
            }

            if (model == null || string.IsNullOrWhiteSpace(model.OTPCode))
            {
                TempData.Keep("ForgotPassword_AccountName");
                TempData.Keep("ForgotPassword_MaskedPhone");
                return Json(new { success = false, message = "Vui lòng nhập mã OTP." });
            }

            // Gọi lại ForgotPassword với SecudeCode = OTP để lấy ResetToken
            var request = new ClientRequest.CircusAPIs.UserForgotPassword
            {
                AccountName = accountName,
                SecudeCode = model.OTPCode.Trim(),
                ResetMethod = UserForgotPasswordMethod.SMS
            };

            var response = await userClient.ForgotPassword(request);

            if (response == null || !response.Status || response.Data == null || string.IsNullOrEmpty(response.Data.ResetToken))
            {
                TempData.Keep("ForgotPassword_AccountName");
                TempData.Keep("ForgotPassword_MaskedPhone");
                return Json(new { success = false, message = response?.Description ?? "Mã OTP không hợp lệ hoặc đã hết hạn." });
            }

            // Có ResetToken → Redirect tới trang đặt lại mật khẩu
            var resetToken = response.Data.ResetToken;
            var dataSign = $"{accountName}|{resetToken}";
            var sign = Config.GenerateSign(dataSign, Config.GetAppsetting("KeySignEmail"));
            var redirectUrl = Url.Action("ResetPassword", "Home", new { u = accountName, t = resetToken, s = sign });

            return Json(new { success = true, redirectUrl = redirectUrl });
        }

        /// <summary>
        /// Step 3: Form đặt lại mật khẩu sau khi xác thực OTP qua số điện thoại
        /// Token nhận từ redirect sau OTP verify.
        /// </summary>
        [Route("dat-lai-mat-khau")]
        public IActionResult ResetPassword()
        {
            var queryString = Request.QueryString.HasValue ? Request.QueryString.Value : "";
            return Redirect($"/?accountModal=reset-password{queryString.Replace("?", "&")}");
        }

        /// <summary>
        /// Step 3 POST: Thực hiện đặt lại mật khẩu
        /// </summary>
        [HttpPost]
        [Route("dat-lai-mat-khau")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.ResetToken) || string.IsNullOrWhiteSpace(model.NewPassword))
            {
                return Json(new { success = false, message = "Vui lòng nhập đầy đủ thông tin." });
            }

            if (model.NewPassword != model.ConfirmPassword)
            {
                return Json(new { success = false, message = "Mật khẩu xác nhận không khớp." });
            }

            var request = new ClientRequest.CircusAPIs.UserResetPassword
            {
                ResetToken = model.ResetToken,
                NewPassword = model.NewPassword,
                Username = model.Username
            };

            var response = await userClient.ResetPassword(request);

            if (response.ResponseCode > 0)
            {
                return Json(new { success = true });
            }

            return Json(new { success = false, message = response.Description ?? "Có lỗi xảy ra, vui lòng thử lại." });
        }

        /// <summary>
        /// Step 4: Đổi mật khẩu thành công
        /// </summary>
        [Route("dat-lai-mat-khau-thanh-cong")]
        public IActionResult ResetPasswordSuccess()
        {
            return Redirect("/?accountModal=password-success");
        }

        /// <summary>
        /// Mask số điện thoại: 0987654321 → 098***4321
        /// </summary>
        private string MaskPhoneNumber(string phone)
        {
            if (string.IsNullOrEmpty(phone) || phone.Length < 7) return phone;
            return phone.Substring(0, 3) + "***" + phone.Substring(phone.Length - 4);
        }

        #endregion

        #region Xác thực email

        [HttpPost]
        [Route("gui-lai-email-xac-thuc")]
        public async Task<IActionResult> ResendVerifyEmail([FromBody] ResendVerifyEmailRequest model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.AccountName))
            {
                return Json(new { success = false, message = "Vui lòng nhập email." });
            }

            var request = new ClientRequest.CircusAPIs.UserResendVerifyEmail
            {
                AccountName = model.AccountName
            };

            var response = await userClient.ResendVerifyEmail(request);

            if (response != null && response.ResponseCode > 0)
            {
                return Json(new { success = true, message = "Đã gửi lại email xác thực thành công." });
            }

            return Json(new { success = false, message = response?.Description ?? "Có lỗi xảy ra, vui lòng thử lại." });
        }

        /// <summary>
        /// Xác thực email từ link gửi trong email sau khi đăng ký
        /// </summary>
        [HttpGet]
        [Route("xac-thuc-email")]
        public async Task<IActionResult> VerifyEmail([FromQuery] string t)
        {
            if (string.IsNullOrWhiteSpace(t))
            {
                TempData["EmailVerificationResult"] = "error";
                TempData["EmailVerificationMessage"] = "Link xác thực không hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            var response = await userClient.VerifyEmail(new APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.UserVerifyEmail
            {
                TokenValue = t
            });

            if (response != null && response.ResponseCode > 0)
            {
                TempData["EmailVerificationResult"] = "success";
            }
            else
            {
                TempData["EmailVerificationResult"] = "error";
                TempData["EmailVerificationMessage"] = response?.Description ?? "Xác thực email thất bại. Link có thể đã hết hạn.";
            }

            return RedirectToAction(nameof(Index));
        }

        #endregion

        #region Gửi lại OTP

        /// <summary>
        /// Gửi lại mã OTP (dùng chung cho Đăng ký và Quên mật khẩu)
        /// ServiceID: 2 = Đăng ký, 103 = Quên mật khẩu
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ResendOTP([FromBody] ResendOTPRequest model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.AccountName))
            {
                return Json(new { success = false, message = "Thông tin không hợp lệ." });
            }

            // Nếu là luồng Quên mật khẩu (ServiceID = 103), giữ lại TempData
            if (model.ServiceID == 103)
            {
                TempData.Keep("ForgotPassword_AccountName");
                TempData.Keep("ForgotPassword_MaskedPhone");
            }

            var request = new ClientRequest.CircusAPIs.UserResendOTP
            {
                AccountName = model.AccountName.Trim(),
                ServiceID = model.ServiceID
            };

            var response = await userClient.ResendOTP(request);

            if (response != null && response.ResponseCode > 0)
            {
                return Json(new { success = true, message = "Đã gửi lại mã OTP thành công." });
            }

            return Json(new { success = false, message = response?.Description ?? "Có lỗi xảy ra, vui lòng thử lại." });
        }

        #endregion

        [HttpGet]
        [Route("search-global")]
        public async Task<IActionResult> GlobalSearch(string? keyword, CancellationToken cancellationToken)
        {
            var response = new DataResponsive<GlobalSearchViewModel>();
            if (!ModelState.IsValid)
            {
                return Json(response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
            }
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return Json(response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vui lòng nhập từ khóa tìm kiếm."));
            }
            keyword = keyword.Trim();
            if (keyword.Length > 200)
            {
                return Json(response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Từ khóa tìm kiếm không được vượt quá 200 ký tự."));
            }

            try
            {
                var result = await _homePageClient.GlobalSearch(new ClientRequest.CircusAPIs.GlobalSearchRequest
                {
                    Keyword = keyword
                }, cancellationToken);
                if (result == null)
                {
                    return Json(response.returnData(EResponseCode.EXCEPTION));
                }
                if (result.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(response.returnData(result));
                }
                if (result.Status != true)
                {
                    return Json(response.returnData(EResponseCode.EXCEPTION));
                }
                if (result.Data?.Items == null || result.Data.TotalMatches < result.Data.Items.Count)
                {
                    return Json(response.returnData(EResponseCode.EXCEPTION));
                }

                var model = new GlobalSearchViewModel { TotalMatches = result.Data.TotalMatches };
                var seen = new HashSet<(string Type, int Id)>();
                foreach (var item in result.Data.Items)
                {
                    if (item == null)
                    {
                        model.IsPartial = true;
                        continue;
                    }
                    if (item.EntityId <= 0)
                    {
                        model.IsPartial = true;
                        continue;
                    }
                    if (string.IsNullOrWhiteSpace(item.Title))
                    {
                        model.IsPartial = true;
                        continue;
                    }
                    var type = item.EntityType?.Trim().ToUpperInvariant();
                    string? detailUrl;
                    switch (type)
                    {
                        case "SHOW":
                            detailUrl = Url.ShowDetail(item.Title, item.EntityId);
                            break;
                        case "NEWS":
                            detailUrl = Url.NewsDetail(item.Title, item.EntityId);
                            break;
                        case "SERVICE":
                            detailUrl = Url.PublicContentUrl(item.DetailUrl);
                            // The verified SP uses this legacy path when the service has no CTA.
                            if (detailUrl == null || string.Equals(item.DetailUrl?.Trim().TrimEnd('/'), $"/dich-vu/{item.EntityId}", StringComparison.OrdinalIgnoreCase))
                            {
                                detailUrl = Url.ServiceDetail(item.Title, item.EntityId);
                            }
                            break;
                        case "VIDEO":
                            detailUrl = Url.PublicContentUrl(item.DetailUrl);
                            break;
                        default:
                            model.IsPartial = true;
                            continue;
                    }
                    if (detailUrl == null)
                    {
                        model.IsPartial = true;
                        continue;
                    }
                    if (!seen.Add((type!, item.EntityId)))
                    {
                        continue;
                    }
                    model.Items.Add(new GlobalSearchItemViewModel
                    {
                        EntityType = type!,
                        EntityTypeName = type switch
                        {
                            "SHOW" => "Sản phẩm nghệ thuật",
                            "VIDEO" => "Video highlight",
                            "NEWS" => "Tin tức",
                            _ => "Dịch vụ"
                        },
                        EntityId = item.EntityId,
                        Title = item.Title.Trim(),
                        SubTitle = item.SubTitle,
                        HighlightText = item.HighlightText,
                        ImageUrl = Url.PublicContentUrl(item.ImageUrl) ?? Url.Content("~/images/home/media-placeholder.svg"),
                        DetailUrl = detailUrl,
                        OpensNewTab = !Url.IsLocalUrl(detailUrl)
                    });
                }
                return Json(response.returnData(model, result));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(response.returnData(EResponseCode.EXCEPTION));
            }
        }

        [HttpGet]
        [Route("search-shows")]
        public async Task<IActionResult> SearchShows(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return Json(new { responseCode = 0, status = false, data = new List<object>() });
            }

            var res = await _homePageClient.GetShowListForDropdown(new ClientRequest.CircusAPIs.HomePageGetShowListForDropdown
            {
                Keyword = keyword
            });
            return Json(res);
        }
    }

    public class ForgotPasswordRequest
    {
        public string Identifier { get; set; }
    }

    public class VerifyOTPRequest
    {
        public string OTPCode { get; set; }
    }

    public class ResetPasswordRequest
    {
        public string ResetToken { get; set; }
        public string NewPassword { get; set; }
        public string ConfirmPassword { get; set; }
        public string Username { get; set; }
    }

    public class ResendVerifyEmailRequest
    {
        public string AccountName { get; set; }
    }

    public class ResendOTPRequest
    {
        public string AccountName { get; set; }
        public int ServiceID { get; set; }
    }
}



