using KinAikya.Application.Abstractions;
using KinAikya.Application.Common;
using KinAikya.Domain.Families;
using Microsoft.EntityFrameworkCore;

namespace KinAikya.Application.Features.Families;

public sealed class FamilyService(IKinAikyaDbContext db, IClock clock, ICurrentUser currentUser) : IFamilyService
{
    public async Task<Result<CreateFamilyResult>> CreateAsync(CreateFamilyRequest request, CancellationToken ct)
    {
        // The endpoint requires authorization, so a missing user here is a wiring bug, not an expected outcome.
        var userId = currentUser.UserId
            ?? throw new InvalidOperationException("CreateFamily called without an authenticated user.");

        // One family per user. The unique index on FamilyMembers.UserId is the backstop for races (handled below).
        if (await db.FamilyMembers.AnyAsync(m => m.UserId == userId, ct))
            return Result.Conflict<CreateFamilyResult>("You already belong to a family.");

        var family = Family.Create(request.Name, userId, clock.UtcNow);
        db.Families.Add(family);
        try
        {
            await db.SaveChangesAsync(ct); // family + admin member in one atomic save (AC-5)
        }
        catch (DbUpdateException)
        {
            // A concurrent request may have committed this user's membership after the check above.
            // Provider-agnostic: stop tracking the failed inserts, then ask the database again.
            db.Families.Entry(family).State = EntityState.Detached;
            foreach (var member in family.Members)
                db.FamilyMembers.Entry(member).State = EntityState.Detached;

            if (await db.FamilyMembers.AnyAsync(m => m.UserId == userId, ct))
                return Result.Conflict<CreateFamilyResult>("You already belong to a family.");
            throw;
        }

        return Result.Ok(new CreateFamilyResult(
            family.Id,
            family.Name,
            family.CreatedAtUtc,
            family.Members
                .Select(m => new FamilyMemberDto(m.Id, m.UserId, m.Role.ToString(), m.JoinedAtUtc))
                .ToList()));
    }
}
