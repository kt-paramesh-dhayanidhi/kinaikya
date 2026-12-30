using KinAikya.Domain.Families;
using Microsoft.EntityFrameworkCore;

namespace KinAikya.Application.Abstractions;

public interface IKinAikyaDbContext
{
    DbSet<Family> Families { get; }
    DbSet<FamilyMember> FamilyMembers { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
