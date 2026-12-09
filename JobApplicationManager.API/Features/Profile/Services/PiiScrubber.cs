using System.Text.RegularExpressions;

namespace JobApplicationManager.API.Features.Profile.Services;

public static partial class PiiScrubber
{
    [GeneratedRegex(@"\b[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}\b", RegexOptions.IgnoreCase)] private static partial Regex EmailRegex();
    [GeneratedRegex(@"(?:https?://|www\.)\S+|(?:linkedin|github)\.com/\S*", RegexOptions.IgnoreCase)] private static partial Regex UrlRegex();
    [GeneratedRegex(@"(?<!\w)(?:\+?\d[\d ().-]{7,}\d)(?!\w)")] private static partial Regex PhoneRegex();
    [GeneratedRegex(@"\b\d{3}\s?\d{2}\b|\b\d{5}(?:-\d{4})?\b")] private static partial Regex PostalRegex();
    [GeneratedRegex(@"\b\d{1,5}\s+[\p{L}0-9.' -]{2,60}\s(?:street|st\.?|road|rd\.?|avenue|ave\.?|väg|gatan|gata|gränd|allé)\b", RegexOptions.IgnoreCase)] private static partial Regex StreetRegex();

    public static string Scrub(string text)
    {
        var lines = (text ?? string.Empty).Replace("\r", "").Split('\n');
        // Skip a short, recognizable contact block at the beginning, but preserve
        // compact or line-break-poor PDFs where the entire CV may be one text line.
        var headerLineCount = 0;
        if (lines.Length > 1)
        {
            var firstLines = lines.Take(Math.Min(4, lines.Length)).ToArray();
            var contactLineIndex = Array.FindIndex(firstLines, IsContactLine);
            if (contactLineIndex >= 0 &&
                firstLines.Take(contactLineIndex).All(line => line.Trim().Length <= 80))
            {
                headerLineCount = contactLineIndex + 1;
            }
        }

        var body = string.Join('\n', lines.Skip(headerLineCount));
        body = EmailRegex().Replace(body, " ");
        body = UrlRegex().Replace(body, " ");
        body = PhoneRegex().Replace(body, " ");
        body = PostalRegex().Replace(body, " ");
        body = StreetRegex().Replace(body, " ");
        return Regex.Replace(body, @"[ \t]{2,}", " ").Trim();
    }

    private static bool IsContactLine(string line) =>
        EmailRegex().IsMatch(line) ||
        UrlRegex().IsMatch(line) ||
        PhoneRegex().IsMatch(line) ||
        PostalRegex().IsMatch(line) ||
        StreetRegex().IsMatch(line);
}
