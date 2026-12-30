using System.Text.RegularExpressions;
using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Statements;

namespace KinAikya.Infrastructure.Statements;

/// <summary>
/// SBI savings account text PDF: a table "Txn Date | Description | Debit | Credit | Balance". A row starts with a date such as
/// "1 Oct 2026"; a line under the narration without one continues it. Any other text after the header, such as a page footer, rejects
/// the file, because the layout of a longer SBI PDF is not known yet. Amounts belong to the column heading they are printed under.
/// </summary>
public sealed class SbiPdfStatementParser : IStatementParser
{
    private static readonly string[] Header = ["Txn", "Date", "Description", "Debit", "Credit", "Balance"];
    private static readonly Regex Amount = new(@"^[\d,]+\.\d{2}$", RegexOptions.CultureInvariant);

    /// <summary>A continuation line starts this close (points) to where the narration above it starts.</summary>
    private const double SameStartTolerance = 3;

    public Issuer Issuer => Issuer.Sbi;
    public StatementFileFormat Format => StatementFileFormat.Pdf;

    public ParseOutcome Parse(Stream content, string? password = null)
    {
        var text = PdfStatementText.Read(content, password);
        if (text.RejectReason is not null)
            return ParseOutcome.Rejected(text.RejectReason);

        var headerIndex = text.Lines.ToList().FindIndex(IsHeader);
        if (headerIndex < 0)
            return ParseOutcome.Rejected("This does not look like an SBI statement PDF: the 'Txn Date' header row was not found.");

        var columns = text.Lines[headerIndex].Skip(3).Select(w => w.Centre).ToArray(); // Debit, Credit, Balance
        var amountsStart = columns[0] - (columns[1] - columns[0]) / 2;

        var rows = new List<ParsedTransaction>();
        var narrationLeft = double.NaN;
        foreach (var line in text.Lines.Skip(headerIndex + 1).Where(l => !IsHeader(l)))
        {
            var rowNumber = rows.Count + 1;
            var dateCell = string.Join(' ', line.Take(3).Select(w => w.Text));
            if (!StatementCells.TryReadDate(dateCell, out _, "d MMM yyyy"))
            {
                // Only narration text may stand on a line of its own; anything else is a layout this parser does not know.
                if (rows.Count == 0
                    || !(Math.Abs(line[0].Left - narrationLeft) <= SameStartTolerance)
                    || line.Any(w => w.Centre >= amountsStart))
                    return ParseOutcome.Rejected($"Transaction row {rowNumber} does not start with a date in 'd MMM yyyy' form.");

                rows[^1] = rows[^1] with { Narration = $"{rows[^1].Narration} {Join(line)}" };
                continue;
            }

            narrationLeft = line.Count > 3 ? line[3].Left : double.NaN;
            var cells = new[] { "", "", "" };
            foreach (var word in line.Skip(3).Where(w => w.Centre >= amountsStart))
            {
                var column = Nearest(columns, word.Centre);
                if (!Amount.IsMatch(word.Text) || cells[column].Length > 0)
                    return ParseOutcome.Rejected($"Transaction row {rowNumber} has an amount that could not be read.");
                cells[column] = word.Text;
            }

            var problem = StatementCells.ReadAccountRow(
                dateCell, "d MMM yyyy", Join(line.Skip(3).Where(w => w.Centre < amountsStart)),
                debit: cells[0], credit: cells[1], balanceCell: cells[2], reference: null, out var row);
            if (problem is not null)
                return ParseOutcome.Rejected($"Transaction row {rowNumber} {problem}");

            rows.Add(row!);
        }

        return rows.Count == 0
            ? ParseOutcome.Rejected("No transactions found in this statement.")
            : ParseOutcome.Accepted(rows);
    }

    private static bool IsHeader(IReadOnlyList<PdfWord> line) => line.Select(w => w.Text).SequenceEqual(Header);

    private static string Join(IEnumerable<PdfWord> words) => string.Join(' ', words.Select(w => w.Text));

    private static int Nearest(double[] columns, double x) =>
        Enumerable.Range(0, columns.Length).MinBy(i => Math.Abs(columns[i] - x));
}
