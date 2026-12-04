using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using WEB.Ticket.Helpers;
using WEB.Ticket.Models;

namespace WEB.Ticket.Controllers
{
    [Route("tin-tuc")]
    public sealed class NewsController : Controller
    {
        private const int FeaturedArticleLimit = 3;
        private readonly IHomePageClient homePageClient;

        public NewsController(IHomePageClient homePageClient)
        {
            this.homePageClient = homePageClient;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(int pageIndex = 1, int? category = null, string? subTag = null)
        {
            if (!ModelState.IsValid || pageIndex < 1 || category <= 0 || subTag?.Trim().Length > 100)
            {
                return BadRequest("Trang hoặc danh mục tin tức không hợp lệ.");
            }
            var request = new ClientRequest.CircusAPIs.HomePageGetNewsList
            {
                PageIndex = pageIndex,
                CategoryID = category,
                NewsOnly = true,
                SubTag = string.IsNullOrWhiteSpace(subTag) ? null : subTag.Trim()
            };
            var model = new NewsIndexViewModel
            {
                SubTag = request.SubTag,
                CategoryID = category,
                Articles = new PagingResponse<HomeNewsViewModel>
                {
                    PageIndex = pageIndex,
                    PageSize = request.PageSize
                }
            };
            var articlesTask = homePageClient.GetNewsList(request);
            var mostViewedTask = homePageClient.GetMostViewedNews(new ClientRequest.CircusAPIs.HomePageGetMostViewedNews
            {
                Limit = FeaturedArticleLimit,
                CategoryID = category,
                ExcludeStandaloneCategories = true
            });
            var subTagsTask = homePageClient.GetNewsSubTagList();
            try
            {
                var response = await articlesTask;
                if (response?.Status == true && response.ResponseCode == EResponseCode.SUCCESS.Id
                    && response.Data?.Items != null && response.Data.TotalRecords >= 0
                    && response.Data.PageIndex == pageIndex && response.Data.PageSize == request.PageSize)
                {
                    model.Articles.Items = MapArticles(response.Data.Items);
                    model.Articles.TotalRecords = response.Data.TotalRecords;
                    model.ArticlesAvailable = response.Data.Items.Count == 0 || model.Articles.Items.Count > 0;
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            try
            {
                var response = await mostViewedTask;
                if (response?.Status == true && response.ResponseCode == EResponseCode.SUCCESS.Id && response.Data != null)
                {
                    model.MostViewedNews = MapArticles(response.Data).Take(FeaturedArticleLimit).ToList();
                    model.MostViewedNewsAvailable = response.Data.Count == 0 || model.MostViewedNews.Count > 0;
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            try
            {
                var response = await subTagsTask;
                if (response?.Status == true && response.ResponseCode == EResponseCode.SUCCESS.Id && response.Data != null)
                {
                    model.SubTags = response.Data.Where(tag => !string.IsNullOrWhiteSpace(tag))
                        .Select(tag => tag.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                    model.SubTagsAvailable = true;
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            return View(model);
        }

        [HttpGet("{slug:minlength(1)}-{id:int:min(1)}", Name = "NewsDetail")]
        public async Task<IActionResult> Detail(string slug, int id)
        {
            var model = new NewsDetailViewModel();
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
                    && response.Data?.Article?.ArticleID == id && !string.IsNullOrWhiteSpace(response.Data.Article.Title))
                {
                    var article = response.Data.Article;
                    var canonicalUrl = Url.NewsDetail(article.Title, article.ArticleID);
                    var requestedUrl = Url.RouteUrl("NewsDetail", new { slug, id });
                    if (!string.Equals(canonicalUrl, requestedUrl, StringComparison.Ordinal))
                    {
                        return RedirectPermanent(canonicalUrl);
                    }
                    model.Article = article;
                    model.ContentHtml = Url.SanitizePublicHtml(article.ContentHTML);
                    model.ImageUrl = Url.PublicContentUrl(article.ThumbnailUrl);
                    model.SeoImageUrl = Url.PublicContentUrl(article.SeoImage) ?? model.ImageUrl;
                    model.PreviousArticle = response.Data.PrevArticle;
                    model.NextArticle = response.Data.NextArticle;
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

        [HttpGet("nhac-kich-lua-tu-dat")]
        public IActionResult PreviousStaticDetail()
        {
            return RedirectToActionPermanent(nameof(Index));
        }

        [HttpGet("danh-muc/{category:int?}")]
        public IActionResult PreviousCategory(int? category)
        {
            return RedirectToActionPermanent(nameof(Index), new { category });
        }

        [HttpGet("chi-tiet/{slug:minlength(1)}-{id:int:min(1)}")]
        public IActionResult PreviousDetail(string slug, int id)
        {
            return RedirectToRoutePermanent("NewsDetail", new { slug, id });
        }

        private List<HomeNewsViewModel> MapArticles(IEnumerable<ClientResponse.CircusAPIs.HomePageNewsModel> articles)
        {
            var result = new List<HomeNewsViewModel>();
            foreach (var article in articles.Where(item => item != null && item.ArticleID > 0
                && !string.IsNullOrWhiteSpace(item.Title)).DistinctBy(item => item.ArticleID))
            {
                result.Add(new HomeNewsViewModel
                {
                    ArticleID = article.ArticleID,
                    Title = article.Title,
                    CategoryName = article.CategoryName,
                    SubTag = article.SubTag?.Trim(),
                    CreatedBy = article.CreatedBy,
                    Description = article.Description,
                    ImageUrl = Url.PublicContentUrl(article.ThumbnailUrl),
                    PublishedAt = article.PublishedAt
                });
            }
            return result;
        }
    }
}
