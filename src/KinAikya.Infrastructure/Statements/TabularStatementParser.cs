using System.Text;
using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Statements;

namespace KinAikya.Infrastructure.Statements;

/// <summary>
/// What every table-shaped statement (CSV or Excel) has in common: optional preamble lines, one header row, then one record per
/// transaction, accepted or rejected as a whole (BR-02). Each issuer still has its own parser that reads its own rows (ADR 0002).
/// </summary>
public abstract class TabularStatementParser : IStatementParser
{
    public abstract Issuer Issuer { get; }
    public virtual StatementFileFormat Format => StatementFileFormat.Csv;

    /// <summary>The header row exactly as the issuer prints it. It is also how a layout is recognised (ADR 0013).</summary>
    protected abstract IReadOnlyList<string> Header { get; }

    /// <summary>
    /// Reads one record. Returns null and the row, or the reason it is unreadable, worded to follow "Transaction row 3 ".
    /// The reason must not contain narrations or account numbers.
    /// </summary>
    protected abstract string? ReadRow(IReadOnlyList<string> cells, out ParsedTransaction? row);

    public ParseOutcome Parse(Stream content, string? password = null)
    {
        var table = ReadTable(content);
        return table is null ? ParseOutcome.Rejected("The file could not be read.") : ParseTable(table);
    }

    /// <summary>The file as records of cells, or null when it cannot be read at all.</summary>
    protected virtual IReadOnlyList<IReadOnlyList<string>>? ReadTable(Stream content) => ReadCsv(content);

    internal static IReadOnlyList<IReadOnlyList<string>>? ReadCsv(Stream content)
    {
        try
        {
            using var reader = new StreamReader(content, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            return CsvTable.Read(reader.ReadToEnd());
        }
        catch (IOException)
        {
            return null;
        }
    }

    internal bool Recognises(IReadOnlyList<IReadOnlyList<string>> table) => HeaderIndex(table) >= 0;

    internal ParseOutcome ParseTable(IReadOnlyList<IReadOnlyList<string>> table)
    {
        var headerIndex = HeaderIndex(table);
        if (headerIndex < 0)
            return ParseOutcome.Rejected($"This does not look like the {Issuer} {Format} layout: its header row was not found.");

        var rows = new List<ParsedTransaction>();
        foreach (var cells in table.Skip(headerIndex + 1))
        {
            if (cells.All(string.IsNullOrWhiteSpace))
                continue;

            var rowNumber = rows.Count + 1;
            if (cells.Count < Header.Count)
                return ParseOutcome.Rejected($"Transaction row {rowNumber} has {cells.Count} columns; expected {Header.Count}.");

            // An unquoted "3,299.00" splits into two cells: reading on would import 3 rupees.
            if (cells.Skip(Header.Count).Any(c => !string.IsNullOrWhiteSpace(c)))
                return ParseOutcome.Rejected($"Transaction row {rowNumber} has more columns than the header.");

            var problem = ReadRow(cells, out var row);
            if (problem is not null)
                return ParseOutcome.Rejected($"Transaction row {rowNumber} {problem}");

            rows.Add(row!);
        }

        return rows.Count == 0
            ? ParseOutcome.Rejected("No transactions found in this statement.")
            : ParseOutcome.Accepted(rows);
    }

    private int HeaderIndex(IReadOnlyList<IReadOnlyList<string>> table)
    {
        for (var i = 0; i < table.Count; i++)
        {
            if (table[i].Take(Header.Count).Select(c => c.Trim()).SequenceEqual(Header))
                return i;
        }

        return -1;
    }
}
