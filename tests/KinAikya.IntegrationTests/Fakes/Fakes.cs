using KinAikya.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace KinAikya.IntegrationTests.Fakes;

public sealed class FakeClock(DateTime utcNow) : IClock
{
    public DateTime UtcNow { get; } = utcNow;
}

public sealed class FakeCurrentUser(Guid? userId) : ICurrentUser
{
    public Guid? UserId { get; } = userId;
}

/// <summary>
/// Runs <paramref name="beforeFirstSave"/> once, just before the first SaveChanges hits the database.
/// Lets a test deterministically commit a competing write between a use case's check and its save.
/// </summary>
public sealed class BeforeFirstSaveInterceptor(Func<CancellationToken, Task> beforeFirstSave) : SaveChangesInterceptor
{
    private bool _ran;

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (!_ran)
        {
            _ran = true;
            await beforeFirstSave(cancellationToken);
        }
        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}

/// <summary>Counts SaveChanges calls so a test can prove a use case saves exactly once.</summary>
public sealed class SaveChangesCounter : SaveChangesInterceptor
{
    public int Count { get; private set; }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Count++;
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
