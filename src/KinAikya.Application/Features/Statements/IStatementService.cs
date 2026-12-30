using KinAikya.Application.Common;

namespace KinAikya.Application.Features.Statements;

public interface IStatementService
{
    Task<Result<UploadStatementResult>> UploadAsync(UploadStatementRequest request, CancellationToken ct);
}
