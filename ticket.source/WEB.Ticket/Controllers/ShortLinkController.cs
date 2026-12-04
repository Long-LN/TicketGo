using APIClient.TicketAPIs.HomePage.IAPIClient;
using Lib.Utils.Helper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.WebUtilities;
using System.Text.RegularExpressions;

namespace WEB.Ticket.Controllers
{
    public class ShortLinkController : Controller
    {
        private readonly ITicketClient _ticketClient;
        private readonly IHomePageClient _homePageClient;

        public ShortLinkController(ITicketClient ticketClient, IHomePageClient homePageClient)
        {
            _ticketClient = ticketClient;
            _homePageClient = homePageClient;
        }

        [HttpGet]
        [Route("s/{shortLink}")]
        public async Task<IActionResult> ResolveShortLink(string shortLink)
        {
            if (string.IsNullOrWhiteSpace(shortLink))
            {
                return RedirectToAction("Index", "BookTicket");
            }

            var response = await _ticketClient.ResolveAffiliateShortLink(new APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.TicketAffiliateResolveShortLinkRequest
            {
                ShortCode = shortLink.Trim()
            });

            if (response == null || response.ResponseCode <= 0 || string.IsNullOrWhiteSpace(response.Data?.TargetUrl))
            {
                return RedirectToAction("Index", "BookTicket");
            }

            var routeValues = await GetBookTicketRouteValues(response.Data.TargetUrl);
            if (routeValues == null)
            {
                return RedirectToAction("Index", "BookTicket");
            }

            return RedirectToRoute("BookTicketShow", routeValues);
        }

        private async Task<RouteValueDictionary?> GetBookTicketRouteValues(string targetUrl)
        {
            var path = targetUrl;
            var query = string.Empty;

            if (Uri.TryCreate(targetUrl, UriKind.Absolute, out var absoluteUri))
            {
                path = absoluteUri.AbsolutePath;
                query = absoluteUri.Query;
            }
            else
            {
                var queryIndex = targetUrl.IndexOf('?');
                if (queryIndex >= 0)
                {
                    path = targetUrl[..queryIndex];
                    query = targetUrl[queryIndex..];
                }
            }

            var queryValues = QueryHelpers.ParseQuery(query);
            var slug = string.Empty;
            var showId = 0;

            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var bookingSegment = segments
                .SkipWhile(x => !string.Equals(x, "dat-ve", StringComparison.OrdinalIgnoreCase))
                .Skip(1)
                .FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(bookingSegment))
            {
                var match = Regex.Match(bookingSegment, @"^(?<slug>.+)-(?<showId>\d+)$");
                if (match.Success)
                {
                    slug = match.Groups["slug"].Value;
                    int.TryParse(match.Groups["showId"].Value, out showId);
                }
            }

            if (showId <= 0 && queryValues.TryGetValue("showId", out var showIdValues))
            {
                int.TryParse(showIdValues.FirstOrDefault(), out showId);
            }

            if (showId <= 0)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(slug))
            {
                var showDetail = await _homePageClient.GetShowDetail(new APIClient.TicketAPIs.HomePage.Models.ClientRequest.CircusAPIs.HomePageGetShowDetail
                {
                    ShowID = showId
                });
                slug = SlugHelper.ToSlug(showDetail?.Data?.ShowName);
            }

            var routeValues = new RouteValueDictionary
            {
                ["slug"] = slug,
                ["showId"] = showId
            };

            AddQueryValue(routeValues, queryValues, "step");
            AddQueryValue(routeValues, queryValues, "scheduleId");
            AddQueryValue(routeValues, queryValues, "af");

            return routeValues;
        }

        private static void AddQueryValue(RouteValueDictionary routeValues, Dictionary<string, Microsoft.Extensions.Primitives.StringValues> queryValues, string key)
        {
            if (queryValues.TryGetValue(key, out var values) && !string.IsNullOrWhiteSpace(values.FirstOrDefault()))
            {
                routeValues[key] = values.FirstOrDefault();
            }
        }
    }
}
