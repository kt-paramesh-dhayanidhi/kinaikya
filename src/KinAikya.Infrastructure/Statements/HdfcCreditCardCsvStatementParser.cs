using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Statements;

namespace KinAikya.Infrastructure.Statements;

/// <summary>HDFC credit card CSV: one amount column where credits end with " Cr", no balance; a row may carry a time.</summary>
public sealed class HdfcCreditCardCsvStatementParser : TabularStatementParser
{
    public override Issuer Issuer => Issuer.Hdfc;

    protected override IReadOnlyList<string> Header { get; } = ["Date", "Transaction Description", "Amount (in Rs.)"];

    protected override string? ReadRow(IReadOnlyList<string> cells, out ParsedTransaction? row) =>
        StatementCells.ReadCardRow(cells[0], narration: cells[1], amountCell: cells[2], reference: null, out row);
}
