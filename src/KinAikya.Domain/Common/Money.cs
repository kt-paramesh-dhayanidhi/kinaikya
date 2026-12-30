using System.Globalization;

namespace KinAikya.Domain.Common;

/// <summary>An amount of rupees held as whole paise. Never a double or a decimal (CLAUDE.md, NFR-12).</summary>
public readonly record struct Money(long Paise)
{
    private const int MaxWholeDigits = 15;

    /// <summary>
    /// Parses text such as "1,20,000.00", "412.5", "800" or "-17.70" into paise.
    /// Lakh and western grouping commas are ignored. Returns false for anything else (letters, a second dot,
    /// more than two decimal places, empty text); the caller decides how to reject the file.
    /// </summary>
    public static bool TryParseRupees(string? text, out Money money)
    {
        money = default;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var s = text.Trim().Replace(",", "");
        var negative = s.StartsWith('-');
        if (negative)
            s = s[1..];

        var parts = s.Split('.');
        if (parts.Length > 2)
            return false;

        var whole = parts[0];
        var fraction = parts.Length == 2 ? parts[1] : "";
        if (whole.Length == 0 || whole.Length > MaxWholeDigits || fraction.Length > 2)
            return false;
        if (!whole.All(char.IsAsciiDigit) || !fraction.All(char.IsAsciiDigit))
            return false;

        var paise = long.Parse(whole, CultureInfo.InvariantCulture) * 100
                    + (fraction.Length == 0 ? 0 : long.Parse(fraction.PadRight(2, '0'), CultureInfo.InvariantCulture));
        money = new Money(negative ? -paise : paise);
        return true;
    }
}
