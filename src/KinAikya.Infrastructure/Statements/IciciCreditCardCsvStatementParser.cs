using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Statements;

namespace KinAikya.Infrastructure.Statements;

/// <summary>ICICI credit card CSV: one amount column where credits end with " CR", a reference number, no balance.</summary>
public sealed class IciciCreditCardCsvStatementParser : TabularStatementParser
{
    public override Issuer Issuer => Issuer.Icici;

    protected override IReadOnlyList<string> Header { get; } =
        ["Date", "Transaction Details", "Reference Number", "Amount (INR)"];

    protected override string? ReadRow(IReadOnlyList<string> cells, out ParsedTransaction? row) =>
        StatementCells.ReadCardRow(
            cells[0], narration: cells[1], amountCell: cells[3], reference: StatementCells.OptionalText(cells[2]), out row);
}
