using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ganss.Xss;
using Microsoft.Extensions.Configuration;

namespace Lib.Utils
{
    public static class ContentSecurity
    {
        public static bool IsSafeRedirectUrl(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }
            var normalizedValue = value.Trim();
            if (normalizedValue.Contains('\\') || normalizedValue.Contains("%5c", StringComparison.OrdinalIgnoreCase) ||
                normalizedValue.Any(char.IsControl))
            {
                return false;
            }
            if (normalizedValue.StartsWith('/') && !normalizedValue.StartsWith("//") &&
                !normalizedValue.StartsWith("/%2f", StringComparison.OrdinalIgnoreCase))
            {
                return Uri.TryCreate(normalizedValue, UriKind.Relative, out _);
            }
            return Uri.TryCreate(normalizedValue, UriKind.Absolute, out var uri) &&
                uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) && uri.UserInfo.Length == 0;
        }

        public const string PasswordMessage = "Mật khẩu phải dài 12–128 ký tự, có chữ hoa, chữ thường, chữ số và ký tự đặc biệt; không có khoảng trắng ở đầu/cuối.";

        public static bool IsStrongPassword(string value) => value != null && value.Length >= 12 && value.Length <= 128
            && value == value.Trim() && value.Any(char.IsUpper) && value.Any(char.IsLower)
            && value.Any(char.IsDigit) && value.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c));

        public static string SanitizeHtml(string value)
        {
            return SanitizeHtml(value, allowImages: true);
        }

        public static string SanitizeHtml(string value, bool allowImages)
        {
            var sanitizer = new HtmlSanitizer();
            sanitizer.AllowedSchemes.Clear();
            sanitizer.AllowedSchemes.Add("https");
            sanitizer.AllowedSchemes.Add("http");
            sanitizer.AllowedAttributes.Remove("id");
            sanitizer.AllowedAttributes.Remove("name");
            if (!allowImages)
            {
                sanitizer.AllowedTags.ExceptWith(new[] { "img", "picture", "source", "video", "audio", "iframe", "object", "embed", "svg", "canvas" });
                sanitizer.AllowedAttributes.ExceptWith(new[] { "src", "srcset", "background", "poster" });
                // Chỉ giữ thuộc tính định dạng không tải ảnh; trình soạn thảo khác dùng chính sách cũ.
                sanitizer.AllowedCssProperties.IntersectWith(new[] {
                    "color", "background-color", "font", "font-family", "font-size", "font-style", "font-weight",
                    "font-variant", "text-align", "text-decoration", "text-indent", "text-transform", "line-height",
                    "letter-spacing", "word-spacing", "white-space", "vertical-align", "list-style-type",
                    "list-style-position", "border", "border-color", "border-style", "border-width", "border-collapse",
                    "border-spacing", "padding", "padding-top", "padding-right", "padding-bottom", "padding-left",
                    "margin", "margin-top", "margin-right", "margin-bottom", "margin-left", "width", "height"
                });
            }
            return sanitizer.Sanitize(value ?? "");
        }

        public static bool IsAllowedFolder(string folder)
        {
            return folder != null &&
                (new[] { "CMS-Editor", "Banner", "NewsArticle", "Staff", "Sponsor", "SitePartner", "SiteService", "BusinessSector", "Capability", "Recruitment" }.Contains(folder)
                || Regex.IsMatch(folder, @"\AShows/[A-Za-z0-9_-]{1,100}\z"));
        }

        public static bool TryGetMediaPath(string value, string mediaRoot, out string relativePath)
        {
            relativePath = "";
            // Reject ambiguous URL forms before System.Uri can normalize dot segments.
            if (string.IsNullOrWhiteSpace(value) || value.Any(char.IsWhiteSpace) || value.Contains('%')
                || value.Contains('\\') || value.Split('/').Any(x => x == "." || x == "..")
                || !Uri.TryCreate(mediaRoot, UriKind.Absolute, out var root)
                || !Uri.TryCreate(value, UriKind.Absolute, out var uri)
                || !(uri.Scheme == "https" || uri.Scheme == "http" && root.Scheme == "http"
                    && uri.IsLoopback && root.IsLoopback && Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") == true)
                || uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0
                || !string.Equals(uri.Authority, root.Authority, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var prefix = root.AbsolutePath.TrimEnd('/') + "/";
            if (!uri.AbsolutePath.StartsWith(prefix, StringComparison.Ordinal))
            {
                return false;
            }
            relativePath = uri.AbsolutePath.Substring(prefix.Length);
            return relativePath.Length > 0 && Regex.IsMatch(relativePath, @"\A[A-Za-z0-9_./-]+\z");
        }

        /// <summary>
        /// Kiểm tra URL ảnh HTTPS thuộc kho media; HTTP loopback chỉ dùng trong local mode.
        /// JPG/JPEG/PNG, thêm SVG/WebP khi bật cờ tương ứng.
        /// Null hoặc rỗng là hợp lệ; URL khác phải qua kiểm tra đường dẫn an toàn.
        /// Chỉ kiểm tra URL, không kiểm tra nội dung file hay quyền upload của thư mục.
        /// </summary>
        /// <param name="value">URL ảnh; có thể null hoặc rỗng nếu không có ảnh.</param>
        /// <param name="mediaRoot">URL gốc tuyệt đối của kho media.</param>
        /// <param name="allowSvg">Cho phép đuôi SVG khi bật.</param>
        /// <param name="allowWebp">Cho phép đuôi WebP khi bật.</param>
        /// <param name="folder">Thư mục tương đối tùy chọn; so khớp đúng hoa/thường và dấu / phân cách.</param>
        public static bool IsImageUrl(string value, string mediaRoot, bool allowSvg = false, bool allowWebp = false, string folder = null)
        {
            if (string.IsNullOrEmpty(value))
            {
                return true;
            }
            return TryGetMediaPath(value, mediaRoot, out var path)
                && (folder == null || path.StartsWith(folder + "/", StringComparison.Ordinal))
                && (new[] { ".jpg", ".jpeg", ".png" }.Contains(Path.GetExtension(path).ToLowerInvariant())
                    || allowSvg && Path.GetExtension(path).Equals(".svg", StringComparison.OrdinalIgnoreCase)
                    || allowWebp && Path.GetExtension(path).Equals(".webp", StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsTrailerUrl(string value, string mediaRoot)
        {
            if (string.IsNullOrEmpty(value))
            {
                return true;
            }
            if (TryGetMediaPath(value, mediaRoot, out var path) && Path.GetExtension(path).Equals(".mp4", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (value.Any(char.IsWhiteSpace) || value.Contains('\\') || !Uri.TryCreate(value, UriKind.Absolute, out var uri)
                || uri.Scheme != "https" || !uri.IsDefaultPort || uri.UserInfo.Length != 0 || uri.Fragment.Length != 0)
            {
                return false;
            }
            return ((uri.Host == "www.youtube.com" || uri.Host == "youtube.com")
                    && (uri.AbsolutePath == "/watch" && Regex.IsMatch(uri.Query, @"(?:\?|&)v=[A-Za-z0-9_-]{11}(?:&|$)")
                        || Regex.IsMatch(uri.AbsolutePath, @"\A/(?:embed|shorts)/[A-Za-z0-9_-]{11}\z")))
                || (uri.Host == "www.youtube-nocookie.com" && Regex.IsMatch(uri.AbsolutePath, @"\A/embed/[A-Za-z0-9_-]{11}\z"))
                || (uri.Host == "youtu.be" && Regex.IsMatch(uri.AbsolutePath, @"\A/[A-Za-z0-9_-]{11}\z"));
        }
    }
}
