namespace KinAikya.Application.Features.Families;

public sealed record CreateFamilyRequest(string Name);

public sealed record CreateFamilyResult(
    Guid Id, string Name, DateTime CreatedAtUtc, IReadOnlyList<FamilyMemberDto> Members);

public sealed record FamilyMemberDto(Guid Id, Guid UserId, string Role, DateTime JoinedAtUtc);
