# ADR 0012: How Application services reach the database

Status: **Undecided** (drafted by Claude on 2026-12-16; the decision is the human's and has not been made)
Date: 2026-12-16
Referenced by: `CLAUDE.md` (Architecture rules), `.claude/skills/dotnet-clean-arch-slices/SKILL.md` (Layering)

## Context
The `dotnet-clean-arch-slices` skill says Application services use `IKinAikyaDbContext`, "a thin interface exposing
`DbSet<T>` and `SaveChangesAsync`", directly, with a repository only where a read is reused and complex. The skill used to
cite "ADR 0007" for this, but ADR 0007 is the BRD's no-mediator decision, so this question now has its own number.
The CreateFamily slice follows the skill: `KinAikya.Application` references the
`Microsoft.EntityFrameworkCore` package and `IKinAikyaDbContext` exposes `DbSet<Family>` and `DbSet<FamilyMember>`.
The code review flagged this as an architecture decision with no written record. Project references still point inward
(Application does not reference Infrastructure), but Application now depends on EF Core types.

## Options (no option chosen)

**A. Accept: Application uses `IKinAikyaDbContext` with `DbSet<T>` directly.**
- For: matches the skill and the existing code, so nothing changes. Services keep EF features (`Include`, `AnyAsync`,
  projections) with no wrapper code.
- Against: Application is tied to EF Core. Service tests need a real provider (SQLite in-memory, as now) rather than plain fakes.

**B. Keep a context interface, but expose only non-EF types.**
- For example `IQueryable<T>` plus add and save methods, with async query helpers supplied by Infrastructure.
- For: removes the EF package from Application, and the query shape stays close to today's.
- Against: EF async operators and `Include` need wrappers or leak back in. This is moderate rework of `FamilyService` and the
  tests, and the skill must change.

**C. A repository interface per area (e.g. `IFamilyRepository`) in Application, implemented in Infrastructure.**
- For: the cleanest separation and the easiest unit tests with fakes; Application has no EF dependency.
- Against: more code per slice, and it contradicts the skill's "repository only where a read is reused and complex" rule.
  `CLAUDE.md` and the skill would need rewriting.

## Decision
To be made by the human. Record the chosen option, the reason in one sentence, and the date here, then set Status to Accepted.

## Consequences
To be written once an option is chosen.
