using KinAikya.Application.Abstractions;
using KinAikya.Domain.Families;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace KinAikya.Infrastructure.Persistence;

public sealed class KinAikyaDbContext(DbContextOptions<KinAikyaDbContext> options)
    : DbContext(options), IKinAikyaDbContext
{
    public DbSet<Family> Families => Set<Family>();
    public DbSet<FamilyMember> FamilyMembers => Set<FamilyMember>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(KinAikyaDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Timestamps are stored as TEXT "yyyy-MM-dd HH:mm:ss.FFFFFFF" (EF Core's SQLite default) and are always UTC (ADR 0011).
        // SQLite keeps no DateTimeKind, so refuse non-UTC values on write and re-stamp Utc on read.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        v => EnsureUtc(v),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
    {
        // A method call, because expression trees cannot contain a throw expression.
        private static DateTime EnsureUtc(DateTime value) =>
            value.Kind == DateTimeKind.Utc
                ? value
                : throw new InvalidOperationException(
                    $"Only UTC DateTime values can be stored; got DateTimeKind.{value.Kind}.");
    }
}
