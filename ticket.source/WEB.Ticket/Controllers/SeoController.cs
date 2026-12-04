using APIClient.TicketAPIs.HomePage.IAPIClient;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Lib.Utils.Helper;
using Lib.Utils.Enum;
using Microsoft.Extensions.Configuration;
using System.Xml.Linq;
using WEB.Ticket.Helpers;

namespace WEB.Ticket.Controllers
{
    public class SeoController : Controller
    {
        private readonly IHomePageClient _homePageClient;
        private readonly IConfiguration configuration;

        public SeoController(IHomePageClient homePageClient, IConfiguration configuration)
        {
            _homePageClient = homePageClient;
            this.configuration = configuration;
        }

        [Route("sitemap.xml")]
        [HttpGet]
        public async Task<IActionResult> Sitemap()
        {
            var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}".TrimEnd('/');

            var sitemapNodes = new List<SitemapNode>
            {
                new SitemapNode(baseUrl + "/"),
                new SitemapNode($"{baseUrl}/ve-chung-toi"),
                new SitemapNode($"{baseUrl}/chinh-sach"),
                new SitemapNode($"{baseUrl}/tin-tuc"),
                new SitemapNode($"{baseUrl}/he-thong-dich-vu"),
                new SitemapNode($"{baseUrl}/san-pham-nghe-thuat")
            };

            Response.Headers.CacheControl = "no-store";
            if (configuration.GetValue<bool>("Ticket:Local:Enabled"))
                sitemapNodes.Add(new SitemapNode($"{baseUrl}/dang-ky-dao-tao"));
            try
            {
                var page = 1;
                int pages;
                do
                {
                    HttpContext.RequestAborted.ThrowIfCancellationRequested();
                    var result = await _homePageClient.GetShowListActive(new APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.HomePageGetShowListActive { PageIndex = page, PageSize = 50 });
                    if (result?.Status != true || result.ResponseCode != EResponseCode.SUCCESS.Id || result.Data?.Items == null
                        || result.Data.PageIndex != page || result.Data.PageSize != 50 || result.Data.TotalRecords < 0)
                        return StatusCode(503, "Chưa tải được sơ đồ trang. Vui lòng thử lại sau.");
                    pages = result.Data.TotalPages;
                    if (pages > 450 || (page < pages && result.Data.Items.Count == 0)) return StatusCode(503);
                    foreach (var show in result.Data.Items)
                        if (show.ShowID > 0 && !string.IsNullOrWhiteSpace(show.ShowName))
                            sitemapNodes.Add(new SitemapNode($"{Request.Scheme}://{Request.Host}{Url.ShowDetail(show.ShowName, show.ShowID)}"));
                    page++;
                } while (page <= pages);
                page = 1;
                do
                {
                    HttpContext.RequestAborted.ThrowIfCancellationRequested();
                    var result = await _homePageClient.GetNewsList(new APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.HomePageGetNewsList { PageIndex = page, PageSize = 50, NewsOnly = true });
                    if (result?.Status != true || result.ResponseCode != EResponseCode.SUCCESS.Id || result.Data?.Items == null
                        || result.Data.PageIndex != page || result.Data.PageSize != 50 || result.Data.TotalRecords < 0)
                        return StatusCode(503, "Chưa tải được sơ đồ trang. Vui lòng thử lại sau.");
                    pages = result.Data.TotalPages;
                    if (pages > 450 || (page < pages && result.Data.Items.Count == 0)) return StatusCode(503);
                    foreach (var article in result.Data.Items)
                        if (article.ArticleID > 0 && !string.IsNullOrWhiteSpace(article.Title))
                            sitemapNodes.Add(new SitemapNode($"{Request.Scheme}://{Request.Host}{Url.NewsDetail(article.Title, article.ArticleID)}"));
                    page++;
                } while (page <= pages);
            }
            catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                Lib.Utils.NLogLogger.PublishException(ex);
                return StatusCode(503, "Chưa tải được sơ đồ trang. Vui lòng thử lại sau.");
            }
            XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
            var xml = new XDocument(new XElement(ns + "urlset", sitemapNodes.Select(node => node.Url).Distinct(StringComparer.Ordinal)
                .Select(url => new XElement(ns + "url", new XElement(ns + "loc", url)))));
            return Content(xml.ToString(), "application/xml", Encoding.UTF8);
        }

        [Route("robots.txt")]
        [HttpGet]
        public IActionResult RobotsTxt()
        {
            var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}".TrimEnd('/');
            Response.Headers.CacheControl = "no-store";
            if (configuration.GetValue<bool>("Ticket:Local:Enabled"))
                return Content("User-agent: *\nDisallow: /\n", "text/plain", Encoding.UTF8);

            var sb = new StringBuilder();
            sb.AppendLine("User-agent: *");
            sb.AppendLine("Allow: /");
            sb.AppendLine("Disallow: /ve-cua-toi");
            sb.AppendLine("Disallow: /dat-ve");
            sb.AppendLine("Disallow: /tai-khoan");
            sb.AppendLine();
            sb.AppendLine($"Sitemap: {baseUrl}/sitemap.xml");

            return Content(sb.ToString(), "text/plain", Encoding.UTF8);
        }
    }

    public class SitemapNode
    {
        public string Url { get; set; }
        public SitemapNode(string url)
        {
            Url = url;
        }
    }
}
