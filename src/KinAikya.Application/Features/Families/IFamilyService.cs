using KinAikya.Application.Common;

namespace KinAikya.Application.Features.Families;

public interface IFamilyService
{
    Task<Result<CreateFamilyResult>> CreateAsync(CreateFamilyRequest request, CancellationToken ct);
}
