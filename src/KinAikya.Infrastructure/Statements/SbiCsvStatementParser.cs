using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Statements;

namespace KinAikya.Infrastructure.Statements;

/// <summary>
/// SBI savings account CSV: a few preamble lines, then the header. Dates look like "1 Sep 2026", amounts use lakh commas
/// ("1,20,000.00") and sit in separate Debit and Credit columns (samples/statements/README.md).
/// </summary>
public sealed class SbiCsvStatementParser : TabularStatementParser
{
    public override Issuer Issuer => Issuer.Sbi;

    protected override IReadOnlyList<string> Header { get; } =
        ["Txn Date", "Value Date", "Description", "Ref No./Cheque No.", "Debit", "Credit", "Balance"];

    protected override string? ReadRow(IReadOnlyList<string> cells, out ParsedTransaction? row) =>
        StatementCells.ReadAccountRow(
            cells[0], "d MMM yyyy", narration: cells[2], debit: cells[4], credit: cells[5], balanceCell: cells[6],
            reference: StatementCells.OptionalText(cells[3]), out row);
}
