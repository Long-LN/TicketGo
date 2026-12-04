using System.Security.Cryptography;
using System.Text.Json;
using static APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace CMS.Helpers;

public static class BannerRevision
{
    public static string Create(BannerCategoryInfo category, IEnumerable<BannerGeneralInfo> banners)
    {
        var snapshot = new
        {
            category.CategoryID, category.CategoryCode, category.Status, category.UpdatedAt,
            Banners = banners.OrderBy(x => x.BannerID).Select(x => new
            {
                x.BannerID, x.Position, x.BannerType, x.BannerName, x.Title, x.ImageUrl,
                x.VideoUrl, x.RedirectUrl, x.ButtonUrl, x.Slogan, x.Description, x.ButtonText,
                x.BannerShape, x.PatternImageUrl, x.Status, x.UpdatedAt
            })
        };
        return Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(snapshot)));
    }
}
