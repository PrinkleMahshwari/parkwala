using System.Net;
using System.Text.RegularExpressions;

namespace ParkWala.API.Helpers
{
    public static partial class InputSanitizer
    {
        // Defense-in-depth for plain-text fields (React also escapes JSX on render)
        public static string CleanText(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;
            var withoutScripts = ScriptOrStyleBlockRegex().Replace(input, string.Empty);
            var withoutTags = HtmlTagRegex().Replace(withoutScripts, string.Empty);
            var withoutControl = ControlCharsRegex().Replace(withoutTags, string.Empty);
            return withoutControl.Trim();
        }

        // Encode dynamic values injected into HTML email bodies (Brevo)
        public static string EncodeHtml(string? input) =>
            WebUtility.HtmlEncode(input ?? string.Empty);

        // Checks actual file signature bytes rather than trusting the filename extension
        public static bool HasValidFileSignature(IFormFile file, string extension)
        {
            Span<byte> header = stackalloc byte[12];
            using var stream = file.OpenReadStream();

            var totalRead = 0;
            while (totalRead < header.Length)
            {
                var read = stream.Read(header[totalRead..]);
                if (read == 0) break;
                totalRead += read;
            }

            return extension.ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => totalRead >= 3
                    && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,

                ".png" => totalRead >= 8
                    && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                    && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,

                ".webp" => totalRead >= 12
                    && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 // RIFF
                    && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50, // WEBP

                ".pdf" => totalRead >= 4
                    && header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46, // %PDF

                _ => false
            };
        }

        [GeneratedRegex(@"<(script|style)\b[^>]*>[\s\S]*?</\1>", RegexOptions.IgnoreCase, 200)]
        private static partial Regex ScriptOrStyleBlockRegex();

        // Strips HTML/comment tags while preserving plain text like "rate < 200 and slots > 2"
        [GeneratedRegex(@"</?[a-zA-Z!][^>]*>", RegexOptions.None, 200)]
        private static partial Regex HtmlTagRegex();

        [GeneratedRegex(@"[\x00-\x08\x0B\x0C\x0E-\x1F\x7F]", RegexOptions.None, 200)]
        private static partial Regex ControlCharsRegex();
    }
}