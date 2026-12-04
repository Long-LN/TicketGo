using Microsoft.AspNetCore.Mvc;

namespace WEB.Ticket.Helpers
{
    public static class PublicUrlHelper
    {
        // Shared by homepage media and banner links; never expose file paths or unsafe schemes.
        public static string? PublicContentUrl(this IUrlHelper url, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            value = value.Trim();
            if (value.Contains('\\') || value.Any(char.IsControl))
            {
                return null;
            }

            if (url.IsLocalUrl(value))
            {
                return url.Content(value);
            }

            if (Uri.TryCreate(value, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
                && !string.IsNullOrWhiteSpace(uri.Host) && string.IsNullOrEmpty(uri.UserInfo))
            {
                return uri.AbsoluteUri;
            }

            return null;
        }
    }
}
