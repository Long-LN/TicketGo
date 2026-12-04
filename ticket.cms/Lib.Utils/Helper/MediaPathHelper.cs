using System;
using System.Linq;

namespace Lib.Utils.Helper
{
    public static class MediaPathHelper
    {
        public static string? ResolvePublicUrl(string? value, string? imageRootUrl)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            var normalizedValue = NormalizePath(value);
            if (IsAbsoluteUrl(normalizedValue))
            {
                return normalizedValue;
            }

            var relativePath = normalizedValue.TrimStart('/');
            if (string.IsNullOrWhiteSpace(imageRootUrl))
            {
                return relativePath;
            }

            if (Uri.TryCreate(imageRootUrl.Trim(), UriKind.Absolute, out var rootUri))
            {
                var rootPath = Uri.UnescapeDataString(rootUri.AbsolutePath).Replace('\\', '/').Trim('/');
                if (!string.IsNullOrWhiteSpace(rootPath) &&
                    relativePath.StartsWith(rootPath + "/", StringComparison.OrdinalIgnoreCase))
                {
                    relativePath = relativePath[(rootPath.Length + 1)..];
                }

                var rootLeaf = rootPath.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
                if (!string.IsNullOrWhiteSpace(rootLeaf) &&
                    relativePath.StartsWith(rootLeaf + "/", StringComparison.OrdinalIgnoreCase))
                {
                    relativePath = relativePath[(rootLeaf.Length + 1)..];
                }
            }

            return $"{imageRootUrl.Trim().TrimEnd('/')}/{relativePath.TrimStart('/')}";
        }

        public static string NormalizeStoredUrl(string? value, string? imageRootUrl)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return ResolvePublicUrl(value, imageRootUrl) ?? string.Empty;
        }

        public static bool IsAbsoluteUrl(string? value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                 value.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
        }

        private static string NormalizePath(string value)
        {
            return value.Trim().Replace('\\', '/');
        }
    }
}
