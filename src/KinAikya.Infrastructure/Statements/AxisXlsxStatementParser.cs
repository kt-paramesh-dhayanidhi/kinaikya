using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Statements;

namespace KinAikya.Infrastructure.Statements;

/// <summary>
/// Axis savings account Excel file: preamble rows, then the header. Dates are text ("01-09-2026"); DR, CR and BAL are numeric cells.
/// </summary>
public sealed class AxisXlsxStatementParser : TabularStatementParser
{
    public override Issuer Issuer => Issuer.Axis;
    public override StatementFileFormat Format => StatementFileFormat.Excel;

    protected override IReadOnlyList<string> Header { get; } =
        ["SRL NO", "Tran Date", "CHQNO", "PARTICULARS", "DR", "CR", "BAL", "SOL"];

    protected override IReadOnlyList<IReadOnlyList<string>>? ReadTable(Stream content) => XlsxTable.Read(content);

    protected override string? ReadRow(IReadOnlyList<string> cells, out ParsedTransaction? row) =>
        StatementCells.ReadAccountRow(
            cells[1], "dd-MM-yyyy", narration: cells[3], debit: cells[4], credit: cells[5], balanceCell: cells[6],
            reference: StatementCells.OptionalText(cells[2]), out row);
}
