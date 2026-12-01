using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace _0_Framework.Application
{
    public static class GenerateSlug
    {
        public static string Slugify(this string phrase)
        {
            var s = phrase.RemoveDiacritics().ToLowerInvariant();
            s = Regex.Replace(s, @"[^\u0600-\u06FF\uFB8A\u067E\u0686\u06AF\u200C\u200Fa-z0-9\s-]",
                ""); // remove invalid characters
            s = Regex.Replace(s, @"\s+", " ").Trim(); // single space
            s = s.Substring(0, s.Length <= 100 ? s.Length : 45).Trim(); // cut and trim
            s = Regex.Replace(s, @"\s", "-"); // insert hyphens
            s = Regex.Replace(s, @"‌", "-"); // half space
            return s;
        }

        public static string RemoveDiacritics(this string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            // Normalize to Form D so precomposed Latin characters (e.g. é) are
            // decomposed into their base letter and combining mark before filtering.
            var normalizedString = text.Normalize(NormalizationForm.FormKC)
                .Normalize(NormalizationForm.FormD);
            var stringBuilder = new StringBuilder();

            foreach (var c in normalizedString)
            {
                var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
                if (unicodeCategory != UnicodeCategory.NonSpacingMark)
                    stringBuilder.Append(c);
            }

            return stringBuilder.ToString().Normalize(NormalizationForm.FormKC);
        }
    }
}