using Microsoft.AspNetCore.Mvc;
using Lib.Utils.Helper;
using Microsoft.AspNetCore.WebUtilities;

namespace WEB.Ticket.Helpers
{
    public static class SlugUrlHelper
    {
        public static string ServiceDetail(this IUrlHelper url, string? title, int serviceId)
        {
            var slug = SlugHelper.ToSlug(title, "dich-vu");
            return url.RouteUrl("ServiceSystemDetail", new { slug, id = serviceId })
                ?? url.Content($"~/he-thong-dich-vu/{slug}-{serviceId}");
        }

        public static string NewsDetail(this IUrlHelper url, string? title, int articleId)
        {
            var slug = SlugHelper.ToSlug(title, "bai-viet");
            return url.RouteUrl("NewsDetail", new { slug, id = articleId })
                ?? url.Content($"~/tin-tuc/{slug}-{articleId}");
        }

        public static string ShowDetail(this IUrlHelper url, string? showName, int showId)
        {
            var normalizedSlug = SlugHelper.ToSlug(showName);

            return url.RouteUrl("ShowDetail", new { slug = normalizedSlug, id = showId })
                ?? url.Content($"~/san-pham-nghe-thuat/{normalizedSlug}-{showId}");
        }

        public static string ShowBooking(this IUrlHelper url, string? showName, int showId, int? step = null, int? scheduleId = null, string? af = null)
        {
            var normalizedSlug = SlugHelper.ToSlug(showName);
            var bookingUrl = url.RouteUrl("BookTicketShow", new { slug = normalizedSlug, showId })
                ?? url.Content($"~/dat-ve/{normalizedSlug}-{showId}");

            var query = new Dictionary<string, string?>();
            if (step.HasValue)
            {
                query["step"] = step.Value.ToString();
            }
            if (scheduleId.HasValue && scheduleId.Value > 0)
            {
                query["scheduleId"] = scheduleId.Value.ToString();
            }
            if (!string.IsNullOrWhiteSpace(af))
            {
                query["af"] = af;
            }

            return query.Count == 0 ? bookingUrl : QueryHelpers.AddQueryString(bookingUrl, query);
        }
    }
}
