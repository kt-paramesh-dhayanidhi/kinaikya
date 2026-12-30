using FluentValidation;
using KinAikya.Application.Abstractions;
using KinAikya.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace KinAikya.Application.Features.Statements;

public sealed class StatementService(
    IKinAikyaDbContext db,
    ICurrentUser currentUser,
    IEnumerable<IStatementParser> parsers,
    IValidator<UploadStatementRequest> validator) : IStatementService
{
    public async Task<Result<UploadStatementResult>> UploadAsync(UploadStatementRequest request, CancellationToken ct)
    {
        // Validated here (not in an endpoint filter) because the request is built from a multipart form, not bound as a body.
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return Result.Invalid<UploadStatementResult>(new Dictionary<string, string[]>(validation.ToDictionary()));

        // The endpoint requires authorization, so a missing user here is a wiring bug.
        var userId = currentUser.UserId
            ?? throw new InvalidOperationException("UploadStatement called without an authenticated user.");

        if (!await db.FamilyMembers.AnyAsync(m => m.UserId == userId, ct))
            return Result.Conflict<UploadStatementResult>("Create or join a family before uploading statements.");

        IssuerParsing.TryParse(request.Issuer, out var issuer);
        IssuerParsing.TryGetFormat(request.FileName, out var format);

        var parser = parsers.FirstOrDefault(p => p.Issuer == issuer && p.Format == format);
        if (parser is null)
            return Result.Invalid<UploadStatementResult>("file", $"{issuer} {format} statements are not supported yet.");

        var outcome = parser.Parse(request.Content, request.PdfPassword);
        if (outcome.IsRejected)
            return Result.Invalid<UploadStatementResult>("file", outcome.RejectReason!);

        var rows = outcome.Rows;
        return Result.Ok(new UploadStatementResult(
            issuer.ToString(),
            Path.GetFileName(request.FileName),
            rows.Count,
            rows.Min(r => (DateOnly?)r.Date),
            rows.Max(r => (DateOnly?)r.Date),
            Stored: false));
    }
}
