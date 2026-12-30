using KinAikya.Domain.Statements;

namespace KinAikya.Application.Features.Statements;

/// <summary>
/// The statement parsing port (ADR 0002): one implementation per issuer and file format, never a generic column mapper.
/// Adding an issuer means adding a parser and registering it; the upload service does not change.
/// </summary>
public interface IStatementParser
{
    Issuer Issuer { get; }
    StatementFileFormat Format { get; }

    /// <summary>
    /// Parses the whole file or rejects it. Must not throw for bad input (return <see cref="ParseOutcome.Rejected"/>),
    /// and must never put narrations, account numbers or passwords into a reject reason or a log.
    /// </summary>
    /// <param name="content">The uploaded file.</param>
    /// <param name="password">Opens a protected PDF. Used for this call only: never stored, cached or logged (NFR-03).</param>
    ParseOutcome Parse(Stream content, string? password = null);
}
