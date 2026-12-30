using KinAikya.Domain.Statements;

namespace KinAikya.Application.Features.Statements;

/// <summary>
/// One statement row after parsing. <see cref="AmountPaise"/> is signed: credit positive, debit negative.
/// The date is the calendar date printed on the statement (IST); no time zone conversion happens in a parser.
/// </summary>
public sealed record ParsedTransaction(
    DateOnly Date,
    string Narration,
    long AmountPaise,
    long? BalancePaise,
    string? Reference);

/// <summary>
/// The result of parsing one file: every row, or a reason the whole file was rejected. Never both.
/// A rejected file imports nothing (BR-02: nothing half-imported).
/// </summary>
public sealed class ParseOutcome
{
    private ParseOutcome(IReadOnlyList<ParsedTransaction> rows, string? rejectReason)
    {
        Rows = rows;
        RejectReason = rejectReason;
    }

    public IReadOnlyList<ParsedTransaction> Rows { get; }
    public string? RejectReason { get; }
    public bool IsRejected => RejectReason is not null;

    public static ParseOutcome Accepted(IReadOnlyList<ParsedTransaction> rows) => new(rows, null);

    public static ParseOutcome Rejected(string reason) => new([], reason);
}
