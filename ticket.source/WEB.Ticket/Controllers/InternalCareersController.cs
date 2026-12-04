using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Helper;
using Microsoft.AspNetCore.Mvc;
using WEB.Ticket.Helpers;
using WEB.Ticket.Models;
using System.Text.Json;

namespace WEB.Ticket.Controllers
{
    public sealed class InternalCareersController : Controller
    {
        private const string InternalCategoryName = "Nội bộ";
        private const int InternalPageSize = 5;
        private const string RecruitmentCategoryName = "Tuyển dụng";
        private const int RecruitmentPageSize = 9;
        private readonly IHomePageClient homePageClient;
        private readonly IRecruitmentClient recruitmentClient;

        public InternalCareersController(IHomePageClient homePageClient, IRecruitmentClient recruitmentClient)
        {
            this.homePageClient = homePageClient;
            this.recruitmentClient = recruitmentClient;
        }

        [HttpGet("noi-bo-tuyen-dung")]
        public IActionResult PreviousIndex()
        {
            return RedirectToActionPermanent(nameof(Index));
        }

        [HttpGet("hoat-dong-noi-bo")]
        public async Task<IActionResult> Index()
        {
            var model = new InternalActivityIndexViewModel();

            try
            {
                var categories = await homePageClient.GetNewsCategoryList();
                if (categories?.Status != true || categories.ResponseCode != EResponseCode.SUCCESS.Id || categories.Data == null)
                {
                    return View(model);
                }

                var category = categories.Data.FirstOrDefault(item => item != null && item.CategoryID > 0
                    && string.Equals(item.CategoryName?.Trim(), InternalCategoryName, StringComparison.OrdinalIgnoreCase));
                if (category == null)
                {
                    model.ArticlesAvailable = true;
                    return View(model);
                }

                var request = new ClientRequest.CircusAPIs.HomePageGetNewsList
                {
                    CategoryID = category.CategoryID,
                    PageIndex = 1,
                    PageSize = InternalPageSize
                };
                var response = await homePageClient.GetNewsList(request);
                if (response?.Status != true || response.ResponseCode != EResponseCode.SUCCESS.Id || response.Data?.Items == null)
                {
                    return View(model);
                }

                model.Articles = response.Data.Items
                    .Where(article => article != null && article.ArticleID > 0
                        && article.CategoryID == category.CategoryID && !string.IsNullOrWhiteSpace(article.Title))
                    .DistinctBy(article => article.ArticleID)
                    .Select(article => new HomeNewsViewModel
                    {
                        ArticleID = article.ArticleID,
                        Title = article.Title,
                        Description = article.Description,
                        ImageUrl = Url.PublicContentUrl(article.ThumbnailUrl),
                        PublishedAt = article.PublishedAt
                    }).ToList();
                model.ArticlesAvailable = response.Data.Items.Count == 0 || model.Articles.Count > 0;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }

            return View(model);
        }

        [HttpGet("hoat-dong-noi-bo/{slug:minlength(1)}-{id:int:min(1)}", Name = "InternalActivityDetail")]
        public async Task<IActionResult> InternalDetails(string slug, int id)
        {
            var model = new InternalActivityDetailViewModel();
            try
            {
                var response = await homePageClient.GetNewsById(new ClientRequest.CircusAPIs.HomePageGetNewsById { ArticleID = id });
                if (response?.ResponseCode == EResponseCode.DATA_NOT_FOUND.Id)
                {
                    Response.StatusCode = StatusCodes.Status404NotFound;
                    model.IsNotFound = true;
                    return View(model);
                }
                if (response?.Status != true || response.ResponseCode != EResponseCode.SUCCESS.Id || response.Data?.Article == null)
                {
                    Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    return View(model);
                }

                var article = response.Data.Article;
                if (article.ArticleID != id)
                {
                    Response.StatusCode = StatusCodes.Status404NotFound;
                    model.IsNotFound = true;
                    return View(model);
                }
                if (string.IsNullOrWhiteSpace(article.Title))
                {
                    Response.StatusCode = StatusCodes.Status404NotFound;
                    model.IsNotFound = true;
                    return View(model);
                }
                if (!string.Equals(article.CategoryName?.Trim(), InternalCategoryName, StringComparison.OrdinalIgnoreCase))
                {
                    Response.StatusCode = StatusCodes.Status404NotFound;
                    model.IsNotFound = true;
                    return View(model);
                }

                var canonicalSlug = SlugHelper.ToSlug(article.Title, "bai-viet");
                var canonicalUrl = Url.RouteUrl("InternalActivityDetail", new { slug = canonicalSlug, id }) ?? Url.Content($"~/hoat-dong-noi-bo/{canonicalSlug}-{id}");
                var requestedUrl = Url.RouteUrl("InternalActivityDetail", new { slug, id });
                if (!string.Equals(canonicalUrl, requestedUrl, StringComparison.Ordinal))
                {
                    return RedirectPermanent(canonicalUrl);
                }

                model.Article = article;
                model.ImageUrl = Url.PublicContentUrl(article.ThumbnailUrl);
                model.SeoImageUrl = Url.PublicContentUrl(article.SeoImage) ?? model.ImageUrl;
                return View(model);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }

            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return View(model);
        }

        [HttpGet("hoat-dong-noi-bo/khong-gia-dinh-le-hoi-tuyet-trang")]
        public IActionResult PreviousInternalDetails()
        {
            return RedirectToActionPermanent(nameof(Index));
        }

        [HttpGet("tuyen-dung")]
        public async Task<IActionResult> Recruitment(int pageIndex = 1)
        {
            if (!ModelState.IsValid || pageIndex < 1)
            {
                return BadRequest("Trang tuyển dụng không hợp lệ.");
            }

            var model = new RecruitmentIndexViewModel
            {
                Articles = new()
                {
                    PageIndex = pageIndex,
                    PageSize = RecruitmentPageSize
                }
            };

            try
            {
                var categories = await homePageClient.GetNewsCategoryList();
                if (categories?.Status != true || categories.ResponseCode != EResponseCode.SUCCESS.Id || categories.Data == null)
                {
                    return View(model);
                }

                var category = categories.Data.FirstOrDefault(item => item != null && item.CategoryID > 0
                    && string.Equals(item.CategoryName?.Trim(), RecruitmentCategoryName, StringComparison.OrdinalIgnoreCase));
                if (category == null)
                {
                    model.ArticlesAvailable = true;
                    return View(model);
                }

                var request = new ClientRequest.CircusAPIs.HomePageGetNewsList
                {
                    CategoryID = category.CategoryID,
                    PageIndex = pageIndex,
                    PageSize = RecruitmentPageSize
                };
                var response = await homePageClient.GetNewsList(request);
                if (response?.Status == true && response.ResponseCode == EResponseCode.SUCCESS.Id
                    && response.Data?.Items != null && response.Data.TotalRecords >= 0
                    && response.Data.PageIndex == pageIndex && response.Data.PageSize == request.PageSize)
                {
                    model.Articles.Items = response.Data.Items
                        .Where(article => article != null && article.ArticleID > 0
                            && article.CategoryID == category.CategoryID && !string.IsNullOrWhiteSpace(article.Title))
                        .DistinctBy(article => article.ArticleID)
                        .Select(article => new HomeNewsViewModel
                        {
                            ArticleID = article.ArticleID,
                            Title = article.Title,
                            Description = article.Description,
                            ImageUrl = Url.PublicContentUrl(article.ThumbnailUrl),
                            PublishedAt = article.PublishedAt
                        }).ToList();
                    model.Articles.TotalRecords = response.Data.TotalRecords;
                    model.ArticlesAvailable = response.Data.Items.Count == 0 || model.Articles.Items.Count > 0;
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }

            return View(model);
        }

        [HttpGet("tuyen-dung/{slug:minlength(1)}-{id:int:min(1)}", Name = "RecruitmentDetail")]
        public async Task<IActionResult> RecruitmentDetails(string slug, int id)
        {
            var model = new RecruitmentDetailViewModel();
            try
            {
                var response = await homePageClient.GetNewsById(new ClientRequest.CircusAPIs.HomePageGetNewsById { ArticleID = id });
                if (response?.ResponseCode == EResponseCode.DATA_NOT_FOUND.Id)
                {
                    Response.StatusCode = StatusCodes.Status404NotFound;
                    model.IsNotFound = true;
                    return View(model);
                }
                if (response?.Status == true && response.ResponseCode == EResponseCode.SUCCESS.Id
                    && response.Data?.Article?.ArticleID == id
                    && !string.IsNullOrWhiteSpace(response.Data.Article.Title))
                {
                    var article = response.Data.Article;
                    if (!string.Equals(article.CategoryName?.Trim(), RecruitmentCategoryName, StringComparison.OrdinalIgnoreCase))
                    {
                        Response.StatusCode = StatusCodes.Status404NotFound;
                        model.IsNotFound = true;
                        return View(model);
                    }

                    var canonicalSlug = SlugHelper.ToSlug(article.Title, "bai-viet");
                    var canonicalUrl = Url.RouteUrl("RecruitmentDetail", new
                    {
                        slug = canonicalSlug,
                        id
                    }) ?? Url.Content($"~/tuyen-dung/{canonicalSlug}-{id}");
                    var requestedUrl = Url.RouteUrl("RecruitmentDetail", new { slug, id });
                    if (!string.Equals(canonicalUrl, requestedUrl, StringComparison.Ordinal))
                    {
                        return RedirectPermanent(canonicalUrl);
                    }

                    model.Article = article;
                    model.ImageUrl = Url.PublicContentUrl(article.ThumbnailUrl);
                    model.SeoImageUrl = Url.PublicContentUrl(article.SeoImage) ?? model.ImageUrl;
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

        [HttpGet("tuyen-dung/videographer-video-editor")]
        public IActionResult PreviousRecruitmentDetails()
        {
            return RedirectToActionPermanent(nameof(Recruitment));
        }

        [HttpGet("tuyen-dung/ket-qua-ung-tuyen")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult ApplicationResult()
        {
            var receiptJson = HttpContext.Session.GetString("CareerApplicationReceipt");
            if (string.IsNullOrEmpty(receiptJson))
            {
                return RedirectToAction(nameof(Recruitment));
            }
            var receipt = JsonSerializer.Deserialize<CareerApplicationReceiptViewModel>(receiptJson);
            if (receipt == null || receipt.SubmissionId <= 0)
            {
                return RedirectToAction(nameof(Recruitment));
            }
            return View(receipt);
        }

        [HttpPost("tuyen-dung/ung-tuyen")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(11 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 11 * 1024 * 1024)]
        public async Task<IActionResult> SubmitApplication(CareerApplicationFormViewModel model, CancellationToken cancellationToken)
        {
            HttpContext.Session.Remove("CareerApplicationReceipt");
            if (model.CvFile != null && (model.CvFile.Length <= 0 || model.CvFile.Length > 10 * 1024 * 1024
                || !new[] { ".pdf", ".doc", ".docx" }.Contains(Path.GetExtension(model.CvFile.FileName).ToLowerInvariant())))
            {
                ModelState.AddModelError(nameof(model.CvFile), "CV phải là PDF, DOC hoặc DOCX và không quá 10 MB.");
            }
            if (ModelState.IsValid)
            {
                try
                {
                    var response = await recruitmentClient.SubmitApplicationAsync(new CareerApplicationRequest
                    {
                        ArticleID = model.ArticleID,
                        FullName = model.FullName.Trim(),
                        PhoneNumber = model.PhoneNumber.Trim(),
                        Email = model.Email.Trim(),
                        CvFile = model.CvFile!,
                        IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    }, cancellationToken);
                    if (response.Status && response.ResponseCode == EResponseCode.SUCCESS.Id && response.Data?.SubmissionId > 0)
                    {
                        HttpContext.Session.SetString("CareerApplicationReceipt", JsonSerializer.Serialize(new CareerApplicationReceiptViewModel
                        {
                            SubmissionId = response.Data.SubmissionId,
                            AppliedPosition = response.Data.AppliedPosition,
                            FullName = model.FullName.Trim(),
                            PhoneNumber = model.PhoneNumber.Trim(),
                            Email = model.Email.Trim(),
                            CvFileName = Path.GetFileName(model.CvFile!.FileName)
                        }));
                        NLogLogger.LogInfo($"Career application receipt: submissionId={response.Data.SubmissionId}; articleId={model.ArticleID}.");
                        return RedirectToAction(nameof(ApplicationResult));
                    }
                    ModelState.AddModelError("", string.IsNullOrWhiteSpace(response.Description)
                        ? "Chưa gửi được hồ sơ. Vui lòng thử lại sau." : response.Description);
                }
                catch (Exception ex)
                {
                    var httpStatus = (ex as HttpRequestException)?.StatusCode;
                    NLogLogger.LogInfo($"Career application request failed: articleId={model.ArticleID}; type={ex.GetType().Name}; httpStatus={(int?)httpStatus}.");
                    ModelState.AddModelError("", "Chưa xác nhận được hồ sơ. Vui lòng liên hệ Ticket trước khi gửi lại.");
                }
            }
            try
            {
                var articleResponse = await homePageClient.GetNewsById(new ClientRequest.CircusAPIs.HomePageGetNewsById { ArticleID = model.ArticleID });
                var article = articleResponse?.Data?.Article;
                if (articleResponse?.Status == true && article?.ArticleID == model.ArticleID
                    && string.Equals(article.CategoryName?.Trim(), RecruitmentCategoryName, StringComparison.OrdinalIgnoreCase))
                {
                    model.Positions = [new CareerPositionViewModel { ArticleID = article.ArticleID, Title = article.Title }];
                }
            }
            catch (Exception ex)
            {
                NLogLogger.LogInfo($"Career position reload failed: type={ex.GetType().Name}.");
            }
            ModelState.AddModelError("", "Vui lòng chọn lại tệp CV trước khi gửi lại.");
            return View("Application", model);
        }
    }
}
