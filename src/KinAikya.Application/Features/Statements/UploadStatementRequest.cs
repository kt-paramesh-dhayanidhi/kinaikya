namespace KinAikya.Application.Features.Statements;

/// <summary>
/// An upload. <see cref="Issuer"/> is text (an enum name, any case) so a bad value becomes a field error, not a binding failure.
/// </summary>
/// <param name="PdfPassword">Opens a protected PDF. Used once, never stored or logged (NFR-03).</param>
public sealed record UploadStatementRequest(
    string Issuer, string FileName, long Length, Stream Content, string? PdfPassword = null)
{
    // A record prints every member by default; the password must not reach a log that way.
    public override string ToString() =>
        $"{nameof(UploadStatementRequest)} {{ Issuer = {Issuer}, FileName = {FileName}, Length = {Length} }}";
}

/// <summary>
/// What an upload returned. <see cref="Stored"/> is always false until the Statements store slice exists
/// (it needs a migration, which waits for human approval).
/// </summary>
public sealed record UploadStatementResult(
    string Issuer,
    string FileName,
    int RowsParsed,
    DateOnly? PeriodFrom,
    DateOnly? PeriodTo,
    bool Stored);
