using KinAikya.Domain.Families;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KinAikya.Infrastructure.Persistence.Configurations;

public sealed class FamilyMemberConfig : IEntityTypeConfiguration<FamilyMember>
{
    public void Configure(EntityTypeBuilder<FamilyMember> b)
    {
        b.ToTable("FamilyMembers");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.UserId).IsRequired();
        b.Property(x => x.Role).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.JoinedAtUtc).IsRequired();

        // One family per user. The service checks first; this index is the backstop for races.
        b.HasIndex(x => x.UserId).IsUnique();
    }
}
