using Lib.Utils.Helper;

namespace Service.Admin.Helper
{
    internal static class ImageUrlResolver
    {
        public static string? Resolve(string? value, string? imageRootUrl)
        {
            return MediaPathHelper.ResolvePublicUrl(value, imageRootUrl);
        }
    }
}
