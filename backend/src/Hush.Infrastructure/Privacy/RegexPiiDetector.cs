using System.Text.RegularExpressions;
using Hush.Application.Common.Interfaces;
using Hush.Application.Common.Models;

namespace Hush.Infrastructure.Privacy;

/// <summary>
/// Deterministic local PII detector and redactor covering email, phone numbers (international + India),
/// Aadhaar-like 12-digit IDs, SSNs, payment cards (with Luhn validation), URLs, social handles, and IPs.
/// </summary>
public sealed partial class RegexPiiDetector : IPiiDetector
{
    public PiiAnalysisResult AnalyzeAndRedact(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new PiiAnalysisResult(false, [], string.Empty);
        }

        var detected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var current = text;

        current = ReplaceIfMatched(current, EmailRegex(), "[email removed]", "email", detected);
        current = ReplaceIfMatched(current, UrlRegex(), "[link removed]", "url", detected);
        current = ReplaceIfMatched(current, IpAddressRegex(), "[ip removed]", "ip_address", detected);
        current = ReplaceIfMatched(current, SsnRegex(), "[id removed]", "ssn", detected);

        // Payment cards checked with Luhn algorithm to avoid false positives on benign numbers
        current = CardCandidateRegex().Replace(current, match =>
        {
            var digits = new string(match.Value.Where(char.IsDigit).ToArray());
            if (digits.Length is >= 13 and <= 19 && PassesLuhn(digits))
            {
                detected.Add("payment_card");
                return "[card removed]";
            }
            return match.Value;
        });

        // Aadhaar-like 12-digit pattern (XXXX XXXX XXXX or 12 consecutive digits)
        current = ReplaceIfMatched(current, AadhaarRegex(), "[id removed]", "national_id", detected);

        // Phone numbers (India +91 / 10-digit mobile starting 6-9, US/global formats)
        current = ReplaceIfMatched(current, InternationalPhoneRegex(), "[phone removed]", "phone", detected);
        current = ReplaceIfMatched(current, IndianMobileRegex(), "[phone removed]", "phone", detected);

        // Social handles (@username) when preceded by whitespace or start of string (not email)
        current = ReplaceIfMatched(current, SocialHandleRegex(), "$1[handle removed]", "social_handle", detected);

        // Simple street address pattern (e.g., "123 Maple Street" or "Flat 4B, MG Road")
        current = ReplaceIfMatched(current, StreetAddressRegex(), "[address removed]", "address", detected);

        return new PiiAnalysisResult(
            HasPii: detected.Count > 0,
            DetectedTypes: detected.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
            RedactedText: current);
    }

    private static string ReplaceIfMatched(
        string input,
        Regex regex,
        string replacement,
        string piiType,
        HashSet<string> detected)
    {
        if (regex.IsMatch(input))
        {
            detected.Add(piiType);
            return regex.Replace(input, replacement);
        }

        return input;
    }

    private static bool PassesLuhn(string digits)
    {
        var sum = 0;
        var alternate = false;
        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var n = digits[i] - '0';
            if (alternate)
            {
                n *= 2;
                if (n > 9) n -= 9;
            }
            sum += n;
            alternate = !alternate;
        }
        return sum % 10 == 0;
    }

    [GeneratedRegex(@"\b[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}\b", RegexOptions.CultureInvariant, 250)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"\bhttps?://[^\s<>""']+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 250)]
    private static partial Regex UrlRegex();

    [GeneratedRegex(@"\b(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d)\b", RegexOptions.CultureInvariant, 250)]
    private static partial Regex IpAddressRegex();

    [GeneratedRegex(@"\b\d{3}-\d{2}-\d{4}\b", RegexOptions.CultureInvariant, 250)]
    private static partial Regex SsnRegex();

    [GeneratedRegex(@"\b(?:\d[ \-]*?){13,19}\b", RegexOptions.CultureInvariant, 250)]
    private static partial Regex CardCandidateRegex();

    [GeneratedRegex(@"\b[2-9]\d{3}[\s\-]\d{4}[\s\-]\d{4}\b|\b[2-9]\d{11}\b", RegexOptions.CultureInvariant, 250)]
    private static partial Regex AadhaarRegex();

    [GeneratedRegex(@"(?<!\w)(?:\+?\d{1,3}[\s.\-]?)?(?:\(\d{2,4}\)[\s.\-]?\d{3,4}[\s.\-]?\d{4}|\d{3}[\s.\-]\d{3}[\s.\-]\d{4}|\+\d{1,3}[\s.\-]?\d{4,5}[\s.\-]?\d{4,6})(?!\w)", RegexOptions.CultureInvariant, 250)]
    private static partial Regex InternationalPhoneRegex();

    [GeneratedRegex(@"(?<!\d)(?:\+91[\s\-]?)?[6-9]\d{9}(?!\d)", RegexOptions.CultureInvariant, 250)]
    private static partial Regex IndianMobileRegex();

    [GeneratedRegex(@"(^|[\s(\[])@[A-Za-z0-9_]{3,30}\b", RegexOptions.CultureInvariant, 250)]
    private static partial Regex SocialHandleRegex();

    [GeneratedRegex(@"\b\d{1,5}\s+[A-Z][a-zA-Z0-9.\-]{2,25}(?:\s+[A-Z][a-zA-Z0-9.\-]{1,20}){0,2}\s+(?:Street|St|Avenue|Ave|Road|Rd|Boulevard|Blvd|Lane|Ln|Drive|Dr|Court|Ct|Apartment|Apt)\b\.?", RegexOptions.CultureInvariant, 250)]
    private static partial Regex StreetAddressRegex();
}
