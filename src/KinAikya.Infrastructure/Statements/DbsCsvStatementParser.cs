using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Statements;

namespace KinAikya.Infrastructure.Statements;

/// <summary>DBS savings account CSV: five columns, "10 Sep 2026" dates, lakh commas, no reference column.</summary>
public sealed class DbsCsvStatementParser : TabularStatementParser
{
    public override Issuer Issuer => Issuer.Dbs;

    protected override IReadOnlyList<string> Header { get; } = ["Date", "Description", "Debit", "Credit", "Balance"];

    protected override string? ReadRow(IReadOnlyList<string> cells, out ParsedTransaction? row) =>
        StatementCells.ReadAccountRow(
            cells[0], "d MMM yyyy", narration: cells[1], debit: cells[2], credit: cells[3], balanceCell: cells[4],
            reference: null, out row);
}
