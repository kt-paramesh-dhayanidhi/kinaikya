using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Common;
using KinAikya.Domain.Statements;

namespace KinAikya.Infrastructure.Statements;

/// <summary>
/// ICICI savings account CSV: a serial number first, "dd/MM/yyyy" dates, and "0.0" printed on the unused side of
/// Withdrawal and Deposit. The transaction date is used, not the value date.
/// </summary>
public sealed class IciciCsvStatementParser : TabularStatementParser
{
    public override Issuer Issuer => Issuer.Icici;

    protected override IReadOnlyList<string> Header { get; } =
    [
        "S No.", "Value Date", "Transaction Date", "Cheque Number", "Transaction Remarks",
        "Withdrawal Amount (INR )", "Deposit Amount (INR )", "Balance (INR )",
    ];

    protected override string? ReadRow(IReadOnlyList<string> cells, out ParsedTransaction? row)
    {
        var withdrawal = cells[5];
        var deposit = cells[6];

        // Blank the unused "0.0" side. When both are zero it is a zero-amount row, kept as a zero withdrawal.
        if (IsZero(deposit))
            deposit = "";
        else if (IsZero(withdrawal))
            withdrawal = "";

        return StatementCells.ReadAccountRow(
            cells[2], "dd/MM/yyyy", narration: cells[4], debit: withdrawal, credit: deposit, balanceCell: cells[7],
            reference: StatementCells.OptionalText(cells[3]), out row);
    }

    private static bool IsZero(string cell) => Money.TryParseRupees(cell, out var amount) && amount.Paise == 0;
}
