using FluentAssertions;
using KinAikya.Application.Common;
using KinAikya.Application.Features.Families;
using KinAikya.Domain.Families;
using KinAikya.Infrastructure.Persistence;
using KinAikya.IntegrationTests.Fakes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace KinAikya.IntegrationTests.Families;

/// <summary>FamilyService against a real KinAikyaDbContext on in-memory SQLite.</summary>
public sealed class FamilyServiceTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 10, 4, 30, 0, DateTimeKind.Utc);
    private static readonly Guid UserId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly SqliteConnection _connection;
    private readonly SaveChangesCounter _saves = new();

    public FamilyServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:;Foreign Keys=True");
        _connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private KinAikyaDbContext NewContext(params IInterceptor[] extraInterceptors) =>
        new(new DbContextOptionsBuilder<KinAikyaDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors([_saves, .. extraInterceptors])
            .Options);

    private FamilyService NewService(KinAikyaDbContext db, Guid? userId) =>
        new(db, new FakeClock(Now), new FakeCurrentUser(userId));

    [Fact]
    public async Task Create_persists_the_family_with_the_caller_as_only_FamilyAdmin_in_one_save()
    {
        Result<CreateFamilyResult> result;
        await using (var db = NewContext())
            result = await NewService(db, UserId).CreateAsync(new CreateFamilyRequest("  Sharma Family "), CancellationToken.None);

        result.Status.Should().Be(ResultStatus.Ok);
        var dto = result.Value!;
        dto.Name.Should().Be("Sharma Family");
        dto.CreatedAtUtc.Should().Be(Now);
        var memberDto = dto.Members.Should().ContainSingle().Subject;
        memberDto.UserId.Should().Be(UserId);
        memberDto.Role.Should().Be("FamilyAdmin");
        memberDto.JoinedAtUtc.Should().Be(Now);

        _saves.Count.Should().Be(1, "family and admin member are saved atomically in one call (AC-5)");

        // Re-read through a fresh context to check what is actually stored.
        await using var verify = NewContext();
        var family = await verify.Families.Include(f => f.Members).SingleAsync();
        family.Id.Should().Be(dto.Id);
        family.Name.Should().Be("Sharma Family");
        family.CreatedByUserId.Should().Be(UserId);
        family.CreatedAtUtc.Should().Be(Now);
        family.CreatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
        var member = family.Members.Should().ContainSingle().Subject;
        member.Id.Should().Be(memberDto.Id);
        member.Role.Should().Be(FamilyRole.FamilyAdmin);
        member.JoinedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task Create_returns_Conflict_and_writes_nothing_when_the_user_already_belongs_to_a_family()
    {
        await using (var db = NewContext())
            await NewService(db, UserId).CreateAsync(new CreateFamilyRequest("First"), CancellationToken.None);
        var savesBefore = _saves.Count;

        Result<CreateFamilyResult> second;
        await using (var db = NewContext())
            second = await NewService(db, UserId).CreateAsync(new CreateFamilyRequest("Second"), CancellationToken.None);

        second.Status.Should().Be(ResultStatus.Conflict);
        second.Error.Should().Be("You already belong to a family.");
        _saves.Count.Should().Be(savesBefore);

        await using var verify = NewContext();
        (await verify.Families.CountAsync()).Should().Be(1);
        (await verify.FamilyMembers.CountAsync()).Should().Be(1);
        (await verify.Families.SingleAsync()).Name.Should().Be("First");
    }

    [Fact]
    public async Task Different_users_can_each_create_a_family()
    {
        await using (var db = NewContext())
            (await NewService(db, UserId).CreateAsync(new CreateFamilyRequest("Sharma"), CancellationToken.None))
                .Status.Should().Be(ResultStatus.Ok);
        await using (var db = NewContext())
            (await NewService(db, Guid.NewGuid()).CreateAsync(new CreateFamilyRequest("Iyer"), CancellationToken.None))
                .Status.Should().Be(ResultStatus.Ok);

        await using var verify = NewContext();
        (await verify.Families.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task Unique_index_on_UserId_rejects_a_second_membership_for_the_same_user()
    {
        // The race backstop: bypass the service check and insert directly.
        await using (var db = NewContext())
        {
            db.Families.Add(Family.Create("First", UserId, Now));
            await db.SaveChangesAsync();
        }

        await using var db2 = NewContext();
        db2.Families.Add(Family.Create("Second", UserId, Now));
        var act = () => db2.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public async Task Saving_a_non_UTC_timestamp_is_refused_by_the_converter_and_writes_nothing(DateTimeKind kind)
    {
        // The domain already rejects non-UTC input, so bypass it through the change tracker
        // to prove the persistence guard holds on its own. The ticks must differ too: DateTime
        // equality ignores Kind, so a Kind-only change is treated as "no change" and not written.
        await using (var db = NewContext())
        {
            var family = Family.Create("Sharma", UserId, Now);
            db.Families.Add(family);
            db.Entry(family).Property(f => f.CreatedAtUtc).CurrentValue = DateTime.SpecifyKind(Now.AddHours(1), kind);

            var act = () => db.SaveChangesAsync();

            // EF Core wraps exceptions thrown while saving in DbUpdateException.
            (await act.Should().ThrowAsync<DbUpdateException>())
                .WithInnerException<InvalidOperationException>()
                .WithMessage($"Only UTC DateTime values can be stored; got DateTimeKind.{kind}.");
        }

        await using var verify = NewContext();
        (await verify.Families.CountAsync()).Should().Be(0);
        (await verify.FamilyMembers.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Create_returns_Conflict_when_a_concurrent_request_commits_a_membership_after_the_check()
    {
        // Deterministic race: the rival family for the same user is committed after AnyAsync has
        // returned false and immediately before this request's SaveChanges reaches the database.
        var commitRival = new BeforeFirstSaveInterceptor(async ct =>
        {
            await using var rival = NewContext();
            rival.Families.Add(Family.Create("Rival", UserId, Now));
            await rival.SaveChangesAsync(ct);
        });

        Result<CreateFamilyResult> result;
        await using (var db = NewContext(commitRival))
            result = await NewService(db, UserId).CreateAsync(new CreateFamilyRequest("Mine"), CancellationToken.None);

        result.Status.Should().Be(ResultStatus.Conflict);
        result.Error.Should().Be("You already belong to a family.");

        await using var verify = NewContext();
        (await verify.Families.SingleAsync()).Name.Should().Be("Rival");
        (await verify.FamilyMembers.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Create_rethrows_a_save_failure_that_is_not_the_callers_membership()
    {
        var failSave = new BeforeFirstSaveInterceptor(_ => throw new DbUpdateException("Some other failure."));

        await using (var db = NewContext(failSave))
        {
            var act = () => NewService(db, UserId).CreateAsync(new CreateFamilyRequest("Mine"), CancellationToken.None);
            await act.Should().ThrowAsync<DbUpdateException>().WithMessage("Some other failure.");
        }

        await using var verify = NewContext();
        (await verify.Families.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Create_without_an_authenticated_user_is_a_wiring_bug_and_writes_nothing()
    {
        await using (var db = NewContext())
        {
            var act = () => NewService(db, null).CreateAsync(new CreateFamilyRequest("Sharma"), CancellationToken.None);
            await act.Should().ThrowAsync<InvalidOperationException>();
        }

        _saves.Count.Should().Be(0);
        await using var verify = NewContext();
        (await verify.Families.CountAsync()).Should().Be(0);
    }
}
