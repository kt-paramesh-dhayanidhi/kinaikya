using System.Globalization;
using System.Text.RegularExpressions;
using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Common;

namespace KinAikya.Infrastructure.Statements;

/// <summary>
/// Axis credit card statement as layout text, one string per printed line:
/// "dd/MM/yyyy  narration  [Debit amount]  [Credit amount]". A long narration wraps onto the next printed line.
/// Debit or credit is decided by which column the amount is printed under. The whole file is accepted or rejected.
/// AxisCreditCardPdfStatementParser turns the PDF into these lines.
/// </summary>
public sealed class AxisCreditCardLayoutParser
{
    private const string DebitHeader = "Debit (Rs.)";
    private const string CreditHeader = "Credit (Rs.)";

    private static readonly Regex RowStart = new(@"^\s*(\d{2}/\d{2}/\d{4})\s{2,}", RegexOptions.CultureInvariant);
    private static readonly Regex AmountAtEnd = new(@"([\d,]+\.\d{2})\s*$", RegexOptions.CultureInvariant);

    public ParseOutcome Parse(IReadOnlyList<string> lines)
    {
        var headerIndex = -1;
        for (var i = 0; i < lines.Count; i++)
        {
            if (lines[i].Contains(DebitHeader, StringComparison.Ordinal) && lines[i].Contains(CreditHeader, StringComparison.Ordinal))
            {
                headerIndex = i;
                break;
            }
        }

        if (headerIndex < 0)
            return ParseOutcome.Rejected("This does not look like an Axis credit card statement: the Debit and Credit header was not found.");

        var header = lines[headerIndex];
        var debitEnd = header.IndexOf(DebitHeader, StringComparison.Ordinal) + DebitHeader.Length;
        var creditEnd = header.IndexOf(CreditHeader, StringComparison.Ordinal) + CreditHeader.Length;
        var midpoint = (debitEnd + creditEnd) / 2;

        var rows = new List<ParsedTransaction>();
        for (var i = headerIndex + 1; i < lines.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]) || lines[i].Trim() == header.Trim())
                continue;

            var rowNumber = rows.Count + 1;
            var start = RowStart.Match(lines[i]);
            if (!start.Success)
                return ParseOutcome.Rejected($"Transaction row {rowNumber} does not start with a date in 'dd/MM/yyyy' form.");

            var text = lines[i].TrimEnd();
            var amount = AmountAtEnd.Match(text);
            if (!amount.Success)
                return ParseOutcome.Rejected($"Transaction row {rowNumber} has no amount.");

            var narration = text[start.Length..amount.Index].Trim();
            var narrationEnd = start.Length + narration.Length;

            // A narration that wrapped onto the next printed lines: join them so the row carries the whole narration.
            while (i + 1 < lines.Count && IsContinuation(lines[i + 1], start.Length))
            {
                var continuation = lines[i + 1].Trim();
                narration += " " + continuation;
                text = text.Insert(narrationEnd, " " + continuation);
                narrationEnd += 1 + continuation.Length;
                amount = AmountAtEnd.Match(text);
                i++;
            }

            var isDebit = amount.Index + amount.Length <= midpoint;

            if (!Money.TryParseRupees(amount.Groups[1].Value, out var money))
                return ParseOutcome.Rejected($"Transaction row {rowNumber} has an amount that could not be read.");
            if (!DateOnly.TryParseExact(start.Groups[1].Value, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                return ParseOutcome.Rejected($"Transaction row {rowNumber} has a date that could not be read.");

            rows.Add(new ParsedTransaction(
                date,
                string.Join(' ', narration.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)),
                isDebit ? -money.Paise : money.Paise,
                null,
                null));
        }

        return rows.Count == 0
            ? ParseOutcome.Rejected("The statement has no transaction rows.")
            : ParseOutcome.Accepted(rows);
    }

    /// <summary>Text printed under the narration, with no amount of its own. Anything else must be a row or the file is rejected.</summary>
    private static bool IsContinuation(string line, int narrationStart) =>
        line.Trim().Length > 0
        && Math.Abs(line.Length - line.TrimStart().Length - narrationStart) <= 1
        && !AmountAtEnd.IsMatch(line);
}
