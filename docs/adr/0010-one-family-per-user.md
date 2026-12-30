# ADR 0010: One family per user

Status: Proposed (drafted by Claude on 2026-12-16 at the human's request; the human accepts, edits or rejects)
Date: 2026-12-10 (decision made at checkpoint 1); recorded 2026-12-16
Feature: Families/CreateFamily (BR-19), `docs/specs/families-create-family.md` AC-3

## Context
A user could, in principle, belong to several families (for example a married adult in both their own and their parents'
household). Every later feature (statements, timeline, family vs individual views, dashboards) has to know which family a
member's data belongs to. Allowing several families per user would push a "current family" choice into every one of them.

## Decision
A user belongs to at most one family.
- `FamilyService.CreateAsync` checks for an existing membership first and returns `409 Conflict` ("You already belong to a family.").
- A unique index on `FamilyMembers.UserId` (`IX_FamilyMembers_UserId`, migration `InitialFamilies`) is the backstop for races:
  if a concurrent request commits first, the save fails, the service re-checks and returns 409. Any other save failure is rethrown.

## Consequences
- Simple model: a user's family is found by one indexed lookup, and no "active family" selector is needed.
- Multi-household members are not supported. Lifting this later means dropping the unique index (a migration), adding a
  family selector to every family-scoped feature, and re-thinking the internal-transfer rule across families.
- Covered by tests: `FamilyServiceTests` (conflict, unique-index backstop, deterministic race) and `CreateFamilyEndpointTests` (AC-3).
