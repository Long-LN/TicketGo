using DataAccess.AdminAPI.DTO;
using DataAccess.Ticket.DTO;
using Lib.Utils.Helper;
using Model.Admin;

namespace APIs.Admin.Helpers;

// Classify the complete-category write before any service can protect media or mutate rows.
internal static class LocalBannerBatchPermission
{
    internal static bool CanSave(BannerBatchSave_RequestData request, UserFunction permission,
        BannerCategoryDto? category, IReadOnlyList<BannerDto> stored, string? imageRoot)
    {
        if (!permission.IsGrant || permission.FunctionID <= 0 || category == null)
        {
            return false;
        }
        if (!permission.IsInsert && !permission.IsUpdate && !permission.IsDelete)
        {
            return false;
        }
        if (request.Banners == null || request.Banners.Any(item => item == null || item.BannerID < 0))
        {
            return false;
        }
        if (!string.Equals(category.CategoryCode, request.CategoryCode, StringComparison.Ordinal)
            || stored.Any(item => item.CategoryID != category.CategoryID)
            || stored.Select(item => item.BannerID).Distinct().Count() != stored.Count)
        {
            return false;
        }
        var submitted = request.Banners.Where(item => item.BannerID > 0).ToList();
        if (submitted.Select(item => item.BannerID).Distinct().Count() != submitted.Count)
        {
            return false;
        }
        var currentById = stored.ToDictionary(item => item.BannerID);
        if (submitted.Any(item => !currentById.ContainsKey(item.BannerID)))
        {
            return false;
        }
        var retainedIds = submitted.Select(item => item.BannerID).ToHashSet();
        var needsInsert = request.Banners.Any(item => item.BannerID == 0);
        var needsDelete = stored.Any(item => !retainedIds.Contains(item.BannerID));
        if (needsInsert && !permission.IsInsert)
        {
            return false;
        }
        if (needsDelete && !permission.IsDelete)
        {
            return false;
        }
        var needsUpdate = request.CategoryStatus != null && request.CategoryStatus != category.Status;
        foreach (var item in submitted)
        {
            var current = currentById[item.BannerID];
            if (item.BannerName != current.BannerName || item.BannerType != current.BannerType
                || item.Title != current.Title || item.Slogan != current.Slogan
                || item.Description != current.Description || item.ButtonText != current.ButtonText
                || item.ButtonUrl != current.ButtonUrl || item.RedirectUrl != current.RedirectUrl
                || item.VideoUrl != current.VideoUrl || item.BannerShape != current.BannerShape
                || MediaPathHelper.NormalizeStoredUrl(item.ImageUrl, imageRoot) != MediaPathHelper.NormalizeStoredUrl(current.ImageUrl, imageRoot)
                || MediaPathHelper.NormalizeStoredUrl(item.PatternImageUrl, imageRoot) != MediaPathHelper.NormalizeStoredUrl(current.PatternImageUrl, imageRoot))
            {
                needsUpdate = true;
            }
        }
        var ordered = stored.OrderBy(item => item.Position).ThenBy(item => item.BannerID).ToList();
        var submittedById = submitted.ToDictionary(item => item.BannerID);
        foreach (var type in new[] { "IMAGE", "VIDEO" })
        {
            var before = ordered.Where(item => item.BannerType == type && retainedIds.Contains(item.BannerID)).Select(item => item.BannerID);
            var after = submitted.Where(item => item.BannerType == type).Select(item => item.BannerID);
            if (!before.SequenceEqual(after))
            {
                needsUpdate = true;
            }
        }
        // CMS keeps videos in their existing slots while applying the submitted image list.
        // Removing an image may shift a video relative to another image without requiring Update.
        var images = new Queue<BannerBatchItem_RequestData>(request.Banners.Where(item => item.BannerType == "IMAGE"));
        var expected = new List<BannerBatchItem_RequestData>();
        foreach (var current in ordered)
        {
            if (current.BannerType == "VIDEO")
            {
                if (submittedById.TryGetValue(current.BannerID, out var retained))
                {
                    expected.Add(retained);
                }
            }
            else if (images.Count > 0)
            {
                expected.Add(images.Dequeue());
            }
        }
        expected.AddRange(images);
        expected.AddRange(request.Banners.Where(item => item.BannerID == 0 && item.BannerType == "VIDEO"));
        if (!expected.SequenceEqual(request.Banners))
        {
            needsUpdate = true;
        }
        return !needsUpdate || permission.IsUpdate;
    }
}
