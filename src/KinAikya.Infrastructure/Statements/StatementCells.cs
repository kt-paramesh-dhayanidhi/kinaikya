using System.Globalization;
using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Common;

namespace KinAikya.Infrastructure.Statements;

/// <summary>Cell readers shared by the parsers. Each returns false for anything it cannot read exactly; nothing is guessed.</summary>
internal static class StatementCells
{
    /// <summary>A bank account row with separate debit and credit cells. Returns null, or why the row is unreadable.</summary>
    public static string? ReadAccountRow(
        string dateCell, string dateFormat, string narration, string debit, string credit, string balanceCell, string? reference,
        out ParsedTransaction? row)
    {
        row = null;
        if (!TryReadDate(dateCell, out var date, dateFormat))
            return $"has a date that is not in '{dateFormat}' form.";
        if (!TryReadDebitOrCredit(debit, credit, out var amount))
            return "must have exactly one readable debit or credit amount.";
        if (!TryReadBalance(balanceCell, out var balance))
            return "has a balance that could not be read.";

        row = new ParsedTransaction(date, CollapseWhitespace(narration), amount, balance, reference);
        return null;
    }

    /// <summary>A credit card row with one amount cell and no balance. Returns null, or why the row is unreadable.</summary>
    public static string? ReadCardRow(
        string dateCell, string narration, string amountCell, string? reference, out ParsedTransaction? row)
    {
        row = null;
        // Some card rows carry the IST time of the purchase; the printed calendar date is the one that counts.
        if (!TryReadDate(dateCell, out var date, "dd/MM/yyyy", "dd/MM/yyyy HH:mm"))
            return "has a date that is not in 'dd/MM/yyyy' form.";
        if (!TryReadCardAmount(amountCell, out var amount))
            return "has an amount that could not be read.";

        row = new ParsedTransaction(date, CollapseWhitespace(narration), amount, null, reference);
        return null;
    }

    /// <summary>Reads the calendar date printed on the statement (IST). A printed time is dropped, never converted.</summary>
    public static bool TryReadDate(string cell, out DateOnly date, params string[] formats)
    {
        var read = DateTime.TryParseExact(cell.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value);
        date = DateOnly.FromDateTime(value);
        return read;
    }

    /// <summary>Exactly one of the two cells is filled in: debit gives negative paise, credit positive.</summary>
    public static bool TryReadDebitOrCredit(string debit, string credit, out long signedPaise)
    {
        signedPaise = 0;
        var hasDebit = !string.IsNullOrWhiteSpace(debit);
        if (hasDebit == !string.IsNullOrWhiteSpace(credit))
            return false;
        if (!Money.TryParseRupees(hasDebit ? debit : credit, out var amount))
            return false;

        signedPaise = hasDebit ? -amount.Paise : amount.Paise;
        return true;
    }

    /// <summary>A card statement's single amount column: a "Cr" suffix (any case) is a credit, no suffix is a debit.</summary>
    public static bool TryReadCardAmount(string cell, out long signedPaise)
    {
        signedPaise = 0;
        var text = cell.Trim();
        var isCredit = text.EndsWith("cr", StringComparison.OrdinalIgnoreCase);
        if (isCredit)
            text = text[..^2];
        if (!Money.TryParseRupees(text, out var amount))
            return false;

        signedPaise = isCredit ? amount.Paise : -amount.Paise;
        return true;
    }

    /// <summary>The balance is optional: a blank cell reads as null, an unreadable one fails.</summary>
    public static bool TryReadBalance(string cell, out long? paise)
    {
        paise = null;
        if (string.IsNullOrWhiteSpace(cell))
            return true;
        if (!Money.TryParseRupees(cell, out var balance))
            return false;

        paise = balance.Paise;
        return true;
    }

    /// <summary>A narration wrapped onto several lines becomes one line, single-spaced.</summary>
    public static string CollapseWhitespace(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public static string? OptionalText(string cell) =>
        string.IsNullOrWhiteSpace(cell) ? null : cell.Trim();
}
