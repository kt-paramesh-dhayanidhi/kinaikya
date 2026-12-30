namespace KinAikya.Domain.Families;

public sealed class FamilyMember
{
    private FamilyMember() { } // EF Core

    private FamilyMember(Guid familyId, Guid userId, FamilyRole role, DateTime joinedAtUtc)
    {
        Id = Guid.NewGuid();
        FamilyId = familyId;
        UserId = userId;
        Role = role;
        JoinedAtUtc = joinedAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid FamilyId { get; private set; }
    public Guid UserId { get; private set; }
    public FamilyRole Role { get; private set; }
    public DateTime JoinedAtUtc { get; private set; }

    // Only the Family aggregate creates members.
    internal static FamilyMember Create(Guid familyId, Guid userId, FamilyRole role, DateTime joinedAtUtc) =>
        new(familyId, userId, role, joinedAtUtc);
}
