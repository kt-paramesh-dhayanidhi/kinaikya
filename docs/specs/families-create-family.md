# Spec: Families/CreateFamily (BR-19)

Status: APPROVED by the human (checkpoint 1, 2026-12-10; marked approved on 2026-12-16 at the human's request, which also covers
the later edits to the authentication section and the schema timestamp format). Originally drafted by Claude from the `docs/PLAN.md` block.
Brief: `docs/BRIEF.md` section E (BR-19, Family and roles, Must) and "User roles".

## Scope
An authenticated user creates a family and becomes its only member, with role `FamilyAdmin`.

**Out of scope:** inviting members, assigning other roles, login or token issuing, GET family, UI, Serilog, AutoMapper,
generating or applying the migration (the schema is described below; the migration waits for human approval).

## Endpoint
`POST /api/v1/families` (requires an authenticated user)

Request:
```json
{ "name": "Sharma Family" }
```

Response `201 Created` (no `Location` header until a GET endpoint exists):
```json
{
  "id": "6f1c…",
  "name": "Sharma Family",
  "createdAtUtc": "2026-12-10T04:30:00Z",
  "members": [
    { "id": "a2b9…", "userId": "<caller's user id>", "role": "FamilyAdmin", "joinedAtUtc": "2026-12-10T04:30:00Z" }
  ]
}
```

## Acceptance criteria
- **AC-1** A `POST /api/v1/families` with `{ "name": "Sharma Family" }` by an authenticated user returns 201 with the family id, the name, the created time (UTC), and exactly one member: the caller, with role `FamilyAdmin`.
- **AC-2** The name is required and trimmed, and must be 1 to 100 characters after trimming. Otherwise the response is 400 ProblemDetails (validation problem) that names the `Name` field. Whitespace-only counts as empty.
- **AC-3** A user who already belongs to a family cannot create another one: 409 Conflict ProblemDetails, and nothing is written (one family per user).
- **AC-4** An unauthenticated request returns 401, and nothing is written.
- **AC-5** The family and the admin member are saved in a single `SaveChangesAsync` call (atomic).

## Rules
- The creator's identity comes only from the authenticated principal, through the `ICurrentUser` port (claims-based). It is never taken from the request body.
- The created and joined timestamps come from `IClock` and are stored in UTC.
- `Result<T>` statuses: Ok, Invalid, Conflict. A 401 is produced by the authorization middleware, not by the service.

## Schema (described here; the migration `InitialFamilies` is generated only after human approval)
| Table | Column | Type | Notes |
|---|---|---|---|
| Families | Id | TEXT (Guid) | PK |
| | Name | TEXT(100) | required |
| | CreatedByUserId | TEXT (Guid) | required |
| | CreatedAtUtc | TEXT | UTC, `yyyy-MM-dd HH:mm:ss.FFFFFFF` (EF Core SQLite default; ADR 0011) |
| FamilyMembers | Id | TEXT (Guid) | PK |
| | FamilyId | TEXT (Guid) | FK → Families.Id, ON DELETE RESTRICT |
| | UserId | TEXT (Guid) | **unique index** (one family per user, as a backstop to the service check) |
| | Role | TEXT(20) | enum stored as string |
| | JoinedAtUtc | TEXT | UTC, `yyyy-MM-dd HH:mm:ss.FFFFFFF` (EF Core SQLite default; ADR 0011) |

SQLite: `foreign_keys` on, WAL off.

## Temporary authentication (until the Login slice)
There is no login or token issuing in this slice. In the `Development` and `Testing` environments only, a dev authentication
handler turns an `X-User-Id: <guid>` header into a claims principal (`NameIdentifier` claim). The Login slice replaces it with JWT bearer.
In every other environment a reject-all scheme (`RejectAll`) is the default: it authenticates nobody and ignores the
`X-User-Id` header, so protected endpoints return 401 (not a 500 from a missing scheme). The Login slice replaces it with JWT bearer.

## Test plan
- Unit: `Family.Create` invariants; validator boundaries (empty, whitespace, 100 and 101 characters, trimming).
- Integration (service, in-memory SQLite): AC-1, AC-3 (row counts unchanged), AC-5.
- Integration (WebApplicationFactory, environment `Testing`): AC-1 201 body, AC-2 400, AC-3 409, AC-4 401 (each test asserts the actual status code).
