using Ganss.Xss;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;

namespace WEB.Ticket.Helpers
{
    public static class PublicHtmlHelper
    {
        public static string FormatPublicContent(this IUrlHelper url, string? content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return string.Empty;
            }

            if (Regex.IsMatch(content, @"</?[a-z][^>]*>", RegexOptions.IgnoreCase))
            {
                return url.SanitizePublicHtml(content);
            }

            var text = new TagBuilder("div");
            text.AddCssClass("public-plain-text");
            text.InnerHtml.Append(content);
            using var writer = new StringWriter();
            text.WriteTo(writer, HtmlEncoder.Default);
            return writer.ToString();
        }

        // PublicContentUrl validates individual URLs, not the markup inside rich text.
        // Share this policy across news, shows and services before passing HTML to Views.
        public static string SanitizePublicHtml(this IUrlHelper url, string? html)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return string.Empty;
            }

            var sanitizer = new HtmlSanitizer();
            sanitizer.AllowedTags.Clear();
            sanitizer.AllowedTags.UnionWith(new[]
            {
                "a", "abbr", "b", "blockquote", "br", "caption", "code", "col", "colgroup",
                "dd", "del", "div", "dl", "dt", "em", "figcaption", "figure", "h1", "h2",
                "h3", "h4", "h5", "h6", "hr", "i", "img", "li", "mark", "ol", "p", "pre",
                "s", "small", "source", "span", "strong", "sub", "sup", "table", "tbody",
                "td", "tfoot", "th", "thead", "tr", "u", "ul", "video"
            });
            sanitizer.AllowedAttributes.Clear();
            sanitizer.AllowedAttributes.UnionWith(new[]
            {
                "alt", "colspan", "controls", "height", "href", "poster", "preload", "rel",
                "rowspan", "src", "style", "target", "title", "type", "width"
            });
            // Preserve basic editor formatting without positioning, overlays or CSS resource URLs.
            sanitizer.AllowedCssProperties.Clear();
            sanitizer.AllowedCssProperties.UnionWith(new[]
            {
                "background-color", "border", "border-collapse", "border-color", "border-style",
                "border-width", "color", "font-family", "font-size", "font-style", "font-weight",
                "height", "line-height", "margin", "margin-bottom", "margin-left", "margin-right",
                "margin-top", "max-width", "padding", "text-align", "text-decoration", "width"
            });
            sanitizer.AllowedSchemes.Clear();
            sanitizer.AllowedSchemes.UnionWith(new[] { Uri.UriSchemeHttp, Uri.UriSchemeHttps });
            sanitizer.UriAttributes.UnionWith(new[] { "href", "src", "poster" });
            sanitizer.PostProcessDom += (_, args) =>
            {
                foreach (var element in args.Document.QuerySelectorAll("*"))
                {
                    foreach (var attribute in element.Attributes.ToArray())
                    {
                        if (sanitizer.UriAttributes.Contains(attribute.Name))
                        {
                            var value = attribute.Value.Trim();
                            var isFragment = element.LocalName == "a" && attribute.Name == "href"
                                && value.StartsWith('#') && !value.Contains('\\') && !value.Any(char.IsControl);
                            var safeUrl = isFragment ? value : url.PublicContentUrl(value);
                            if (safeUrl == null)
                            {
                                element.RemoveAttribute(attribute.Name);
                            }
                            else
                            {
                                element.SetAttribute(attribute.Name, safeUrl);
                            }
                        }
                    }

                    if (element.LocalName == "a")
                    {
                        var target = element.GetAttribute("target");
                        if (element.HasAttribute("href") && string.Equals(target, "_blank", StringComparison.OrdinalIgnoreCase))
                        {
                            element.SetAttribute("target", "_blank");
                            element.SetAttribute("rel", "noopener noreferrer");
                        }
                        else
                        {
                            element.RemoveAttribute("target");
                            element.RemoveAttribute("rel");
                        }
                    }
                    else if (element.LocalName == "img" && !element.HasAttribute("src"))
                    {
                        element.SetAttribute("src", url.Content("~/images/home/media-placeholder.svg"));
                    }
                    else if (element.LocalName == "video")
                    {
                        element.SetAttribute("controls", string.Empty);
                    }
                }
            };

            return sanitizer.Sanitize(html);
        }
    }
}
