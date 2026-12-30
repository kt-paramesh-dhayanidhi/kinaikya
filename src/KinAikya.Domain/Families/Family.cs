namespace KinAikya.Domain.Families;

public sealed class Family
{
    public const int NameMaxLength = 100;

    private readonly List<FamilyMember> _members = [];

    private Family() { } // EF Core

    private Family(string name, Guid createdByUserId, DateTime createdAtUtc)
    {
        Id = Guid.NewGuid();
        Name = name;
        CreatedByUserId = createdByUserId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public Guid CreatedByUserId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public IReadOnlyCollection<FamilyMember> Members => _members.AsReadOnly();

    /// <summary>
    /// Creates a family whose only member is the creator, as FamilyAdmin.
    /// Input is validated before this point; a violation here is a bug, so it throws.
    /// </summary>
    public static Family Create(string name, Guid adminUserId, DateTime nowUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
            throw new ArgumentException($"Family name must be at most {NameMaxLength} characters.", nameof(name));
        if (adminUserId == Guid.Empty)
            throw new ArgumentException("Admin user id is required.", nameof(adminUserId));
        if (nowUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(nowUtc));

        var family = new Family(trimmed, adminUserId, nowUtc);
        family._members.Add(FamilyMember.Create(family.Id, adminUserId, FamilyRole.FamilyAdmin, nowUtc));
        return family;
    }
}
