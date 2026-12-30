using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Statements;

namespace KinAikya.Infrastructure.Statements;

/// <summary>
/// HDFC savings account CSV: no preamble, two-digit years ("01/09/26"), no grouping commas, separate Withdrawal and Deposit columns.
/// </summary>
public sealed class HdfcCsvStatementParser : TabularStatementParser
{
    public override Issuer Issuer => Issuer.Hdfc;

    protected override IReadOnlyList<string> Header { get; } =
        ["Date", "Narration", "Chq./Ref.No.", "Value Dt", "Withdrawal Amt.", "Deposit Amt.", "Closing Balance"];

    protected override string? ReadRow(IReadOnlyList<string> cells, out ParsedTransaction? row) =>
        StatementCells.ReadAccountRow(
            cells[0], "dd/MM/yy", narration: cells[1], debit: cells[4], credit: cells[5], balanceCell: cells[6],
            reference: StatementCells.OptionalText(cells[2]), out row);
}
