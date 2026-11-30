using System.Text.RegularExpressions;

namespace E_Commerce.Helpers
{
    public static class MarketingPixelScriptSanitizer
    {
        private static readonly Regex UnsafePattern = new(
            "(<\\s*/?\\s*script\\b)|(<\\s*iframe\\b)|(<\\s*object\\b)|(<\\s*embed\\b)|(javascript:)|(data:text/html)|(onerror\\s*=)|(onload\\s*=)|(eval\\s*\\()|(document\\.write\\s*\\()",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string? Sanitize(string? script)
        {
            if (string.IsNullOrWhiteSpace(script))
                return null;

            var trimmed = script.Trim();
            if (!IsSafe(trimmed))
                throw new InvalidOperationException("Custom script contains unsafe content.");

            return trimmed;
        }

        public static bool IsSafe(string? script)
        {
            if (string.IsNullOrWhiteSpace(script))
                return true;

            return !UnsafePattern.IsMatch(script.Trim());
        }

        public static bool IsValidPixelId(string platform, string pixelId)
        {
            if (string.IsNullOrWhiteSpace(pixelId))
                return false;

            var value = pixelId.Trim();

            return platform.ToLowerInvariant() switch
            {
                "meta" => Regex.IsMatch(value, @"^\d{6,20}$"),
                "tiktok" => Regex.IsMatch(value, @"^[A-Za-z0-9_-]{6,64}$"),
                "google" => Regex.IsMatch(value, @"^(G-[A-Z0-9]{6,20}|AW-\d{6,20}|GT-[A-Z0-9]{6,20})$", RegexOptions.IgnoreCase),
                "snapchat" => Regex.IsMatch(value, @"^[A-Za-z0-9_-]{6,64}$"),
                "linkedin" => Regex.IsMatch(value, @"^\d{6,20}$"),
                _ => false
            };
        }
    }
}