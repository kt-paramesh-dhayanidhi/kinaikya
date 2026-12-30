using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace KinAikya.Application.Features.Statements;

/// <summary>
/// The keys that identify a duplicate row and an internal transfer (ADR 0004, BR-07).
/// Pure functions: no database, no clock. Persistence arrives with the Statements store slice.
/// </summary>
public static class TransactionKeys
{
    /// <summary>The two legs of a transfer may be printed up to this many days apart.</summary>
    public const int TransferWindowDays = 2;

    // Masked card numbers such as 5612XXXXXX4233, and any run of 6+ digits (UPI RRNs, UTRs, ACH ids): these change
    // every time a bank re-issues the same row, so they must not be part of the identity (see ADR 0004).
    private static readonly Regex MaskedCard = new(@"\d{4}X{4,}\d{4}", RegexOptions.CultureInvariant);
    private static readonly Regex LongDigits = new(@"\d{6,}", RegexOptions.CultureInvariant);

    /// <summary>Upper-case, trim, and collapse runs of whitespace. Used to compare narrations.</summary>
    public static string NormaliseNarration(string narration) =>
        string.Join(' ', narration.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    /// <summary>
    /// <see cref="NormaliseNarration"/> plus removal of volatile reference numbers and masked card numbers,
    /// so the same transaction downloaded in two overlapping statements has the same text.
    /// </summary>
    public static string KeyNarration(string narration)
    {
        var upper = NormaliseNarration(narration);
        upper = MaskedCard.Replace(upper, "#");
        upper = LongDigits.Replace(upper, "#");
        return upper;
    }

    /// <summary>
    /// One key per row, in row order. A row's identity is account scope + date + signed paise + normalised narration
    /// + running balance (empty when the statement has none). Rows that are still identical after that
    /// (two genuine equal payments on one day, on a statement with no balance column) get an occurrence number
    /// 1, 2, 3... in file order, so an overlapping statement repeating them produces the same keys again.
    /// </summary>
    /// <param name="accountScope">Identifies the account. Until an Accounts slice exists: "{userId:N}:{issuer}".</param>
    public static IReadOnlyList<string> DuplicateKeys(string accountScope, IReadOnlyList<ParsedTransaction> rows)
    {
        var seen = new Dictionary<string, int>();
        var keys = new List<string>(rows.Count);
        foreach (var row in rows)
        {
            var baseKey = string.Join('|',
                accountScope,
                row.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                row.AmountPaise.ToString(CultureInfo.InvariantCulture),
                KeyNarration(row.Narration),
                row.BalancePaise?.ToString(CultureInfo.InvariantCulture) ?? "");

            seen[baseKey] = seen.GetValueOrDefault(baseKey) + 1;
            var occurrence = seen[baseKey];
            keys.Add(Hash($"{baseKey}|#{occurrence}"));
        }

        return keys;
    }

    /// <summary>
    /// True when a debit in one family account and a credit in a different family account of the same amount
    /// are dated within <see cref="TransferWindowDays"/> days of each other.
    /// </summary>
    public static bool IsTransferPair(
        string accountScopeA, ParsedTransaction a, string accountScopeB, ParsedTransaction b)
    {
        if (accountScopeA == accountScopeB)
            return false;
        if (a.AmountPaise == 0 || a.AmountPaise != -b.AmountPaise)
            return false;

        var days = Math.Abs(a.Date.DayNumber - b.Date.DayNumber);
        return days <= TransferWindowDays;
    }

    /// <summary>
    /// A single-sided transfer: the narration names another member of the same family (for example
    /// "TRANSFER TO MEERA MENON HDFC A/C"), even if the other account's statement was never uploaded.
    /// </summary>
    public static bool NamesFamilyMember(string narration, IEnumerable<string> memberNames)
    {
        var normalised = NormaliseNarration(narration);
        return memberNames
            .Select(NormaliseNarration)
            .Any(name => name.Length > 0 && normalised.Contains(name, StringComparison.Ordinal));
    }

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
