using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Lib.Utils.Helper
{
    public static class SlugHelper
    {
        private const string DefaultSlug = "show";

        public static string ToSlug(string? value, string fallback = DefaultSlug)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return fallback;
            }

            var normalized = value.Trim().ToLowerInvariant()
                .Replace('\u0111', 'd')
                .Replace('\u0110', 'd')
                .Normalize(NormalizationForm.FormD);

            var builder = new StringBuilder(normalized.Length);
            var pendingSeparator = false;

            foreach (var character in normalized)
            {
                var category = CharUnicodeInfo.GetUnicodeCategory(character);
                if (category == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                if (character is >= 'a' and <= 'z')
                {
                    if (pendingSeparator && builder.Length > 0 && builder[^1] != '-')
                    {
                        builder.Append('-');
                    }

                    builder.Append(character);
                    pendingSeparator = false;
                }
                else if (char.IsDigit(character))
                {
                    continue;
                }
                else
                {
                    pendingSeparator = true;
                }
            }

            var slug = Regex.Replace(builder.ToString(), "-{2,}", "-").Trim('-');
            return string.IsNullOrWhiteSpace(slug) ? fallback : slug;
        }
    }
}
