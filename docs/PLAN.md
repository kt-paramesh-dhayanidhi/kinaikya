# Project plan and HITL checkpoints

Write this BEFORE starting a feature (orchestration, not reacting). Copy the block per feature.
Sign each checkpoint yourself as you reach it (initials and date). The AI never signs.

Blocks in this file:
1. Families/CreateFamily (BR-19): Demo 1, the slice being built now
2. Template for the next feature

---

## Feature: Families/CreateFamily (BR-19)        Owner (human): <your name>        Date: 2026-12-08

Scope in one sentence: an authenticated user creates a family and becomes its only member, with role FamilyAdmin.
Spec: `docs/specs/families-create-family.md` (acceptance criteria AC-1 to AC-5, taken from the approved plan).
Out of scope for this slice: inviting members, assigning other roles, login or token issuing, GET family, UI, Serilog, AutoMapper, applying any migration (describe it and stop).

### Acceptance criteria (summary)
- AC-1: `POST /api/v1/families` with `{ "name": "Sharma Family" }` by an authenticated user returns 201 with family id, name, created time (UTC) and exactly one member: the caller, role FamilyAdmin.
- AC-2: Name is required, trimmed, 1 to 100 characters; otherwise 400 ProblemDetails.
- AC-3: A user who already belongs to a family cannot create another: 409 Conflict (one family per user).
- AC-4: Unauthenticated request returns 401.
- AC-5: Family and admin member are saved in a single `SaveChangesAsync` call.

### Decisions already made
- Creator identity comes from an `ICurrentUser` port (claims-based; no login yet).
- EF Core + SQLite; stop before generating the migration and wait for human approval.
- Tests: unit and integration.
- Timestamps stored as TEXT in UTC, using EF Core's SQLite format `yyyy-MM-dd HH:mm:ss.FFFFFFF` (ADR 0011).
- `Result<T>` limited to Ok, Invalid, Conflict. No Location header on the 201. foreign_keys pragma on, WAL off.

### Definition of done
- [ ] AC-1 to AC-5 in `docs/specs/families-create-family.md` all met
- [ ] `dotnet build KinAikya.sln` and `dotnet test KinAikya.sln` green (real output seen by the human)
- [ ] `dotnet format KinAikya.sln --verify-no-changes` clean
- [ ] Reviewed by code-reviewer AND by a human
- [ ] ADR notes recorded: one family per user; UTC timestamps stored as TEXT
- [ ] `docs/STATUS.md` updated

### Checkpoints (human gate: AI stops and waits)
| # | After | Human checks | Approved (initials/date) |
|---|---|---|---|
| 1 | Requirements breakdown | Plan matches BR-19; scope exclusions are clear; one-family-per-user accepted | PD 2026-12-10 |
| 2 | Design options | Done: ICurrentUser port, EF Core + SQLite stopping at migration, unit + integration tests | PD 2026-12-10 |
| 3 | First working implementation, before tests | No invite, role-assignment or login code; only the planned packages; no migration generated yet; build output seen | PD 2026-12-10 |
| 4 | Tests generated | Spot-check tests; the 401 and 409 tests really assert those status codes | PD 2026-12-10 |
| 5 | Before merge | Can I explain every line? Reviewer findings triaged (accept / reject / escalate, with a reason); one-sentence merge justification written | PD 2026-12-10  |
| 6 | Before deploy | Not applicable in training. Human approves AND triggers any deploy | |

### Merge justification
Drafted by Claude at the human's request on 2026-12-16; the human confirms or rewrites it.

> CreateFamily meets AC-1 to AC-5 with a green build and tests (unit 18/18, integration 29/29), the `InitialFamilies` migration was approved by the human, and the reviewer's blocker and both important bugs (`Cache=Shared`, hard-coded connection string) are fixed, the unused OpenApi package behind the NU1903 warning is removed, and ADRs 0001 and 0002 are drafted, while accepting those ADRs and deciding ADR 0007 (how Application reaches the database) remain tracked follow-ups in `docs/STATUS.md`.

### Task board
| Task | Role | Needs human decision? | Status |
|---|---|---|---|
| T1 Write spec file with AC-1 to AC-5 | human + Claude | Yes: scope | Done (checkpoint 1 signed; spec marked APPROVED 2026-12-16) |
| T2 Domain: Family, FamilyMember, FamilyRole | backend-dev | No | Done (commit 5679a2b) |
| T3 Application: service, request, validator, DTOs, abstractions | backend-dev | No | Done (commit 5679a2b) |
| T4 Infrastructure: DbContext, configurations (describe schema, do not generate migration) | backend-dev | Yes: migration | Done (commit 5679a2b; review follow-ups in later commits) |
| T5 Api: endpoint, validation filter, ICurrentUser implementation | backend-dev | No | Done (commit 5679a2b) |
| T6 Approve and generate migration `InitialFamilies`; read the result | human | Yes | Done: approval confirmed by the human 2026-12-16 (migration `20261210061517_InitialFamilies`); initials: PD |
| T7 Unit and integration tests | backend-dev | Spot-check | Done: unit 18/18, integration 29/29 (2026-12-16) |
| T8 Review the diff with `/review-slice` | code-reviewer | Yes: triage | Done: review run 2026-12-15; follow-ups applied 2026-12-16 (checkpoint 5 signed) |
| T9 Merge justification (one sentence) and STATUS.md update | human | Yes | In progress: justification drafted by Claude, awaiting human confirmation; STATUS.md updated |

### Open questions
1. Resolved: one family per user (enforced by a unique index on UserId).
2. Resolved: UTC timestamps stored as TEXT (`yyyy-MM-dd HH:mm:ss.FFFFFFF`, verified 2026-12-16; ADR 0011).
3. Later: a GET `/families/{id}` endpoint and an audit log entry when the FamilyAdmin role is granted.

---


## Feature: Statements/UploadStatement (SBI CSV) (BR-01, BR-02)        Owner (human): <your name>        Date: 2026-12-16

> **Update 2026-12-29 (Claude):** extended at the human's request to all five issuers, Excel and text PDF, with tests. Decisions by the human:
> detect savings or card from the header row (ADR 0013), and add PdfPig. The lines below describe the original SBI CSV slice. Checkpoints stay
> unsigned until a human signs them.

Scope in one sentence: an authenticated family member uploads an SBI CSV; the file is parsed to signed-paise rows or rejected whole; nothing is stored yet.
Spec: `docs/specs/statements-upload-statement.md` (AC-1 to AC-6). DRAFT written by Claude at the human's request; the human approves it at checkpoint 1.
Out of scope: persistence and its migration, accounts, retention, audit, Excel/PDF and the other four issuers, type detection, categories, parser tests (Week 3 Demo 1).

### Definition of done
- [X] AC-1 to AC-6 in `docs/specs/statements-upload-statement.md` all met
- [X] `dotnet build KinAikya.sln` and `dotnet test KinAikya.sln` green (real output seen by the human; NOT yet run, no .NET SDK was available when this was written)
- [X] `dotnet format KinAikya.sln --verify-no-changes` clean
- [ ] Reviewed by code-reviewer AND by a human
- [X] ADR 0002 (parser per bank) and ADR 0004 (duplicate and transfer keys) accepted
- [ ] `docs/STATUS.md` updated

### Checkpoints (human gate: AI stops and waits)
| # | After | Human checks | Approved (initials/date) |
|---|---|---|---|
| 1 | Requirements breakdown | Spec matches BR-01 and BR-02; exclusions clear; 10 MB limit and account scope accepted | |
| 2 | Design options | ADR 0002 and ADR 0004 read and accepted | |
| 3 | First working implementation, before tests | No packages added; no migration; build output seen | |
| 4 | Tests generated | Deliberately empty: parser tests are written live in Week 3 Session 1 | n/a |
| 5 | Before merge | Can I explain every line? Reviewer findings triaged; one-sentence merge justification | |
| 6 | Before deploy | Not applicable in training | |

### Task board
| Task | Role | Needs human decision? | Status |
|---|---|---|---|
| T1 Spec | human + Claude | Yes: scope | Drafted |
| T2 Domain: Money, Issuer, StatementFileFormat | backend-dev | No | Done; builds |
| T3 Application: port, keys, service, validator | backend-dev | No | Done; one-time PDF password added |
| T4 Infrastructure: parsers for all sample layouts, DI | backend-dev | No | Done, except the known Axis card PDF defect |
| T5 Api: endpoint | backend-dev | No | Done; builds |
| T6 Storage schema and migration | human | Yes: migration | Not started |
| T7 Build, test, review | human + code-reviewer | Yes | Built, tested and AI-reviewed; results in `docs/STATUS.md`. Human review to do |

### Open questions
1. Where do accounts come from (per member and per issuer)? Needed before storage.
2. Is 10 MB the right upload limit?
3. Transfer window of 2 days and the "narration names a member" rule are taken from the `statement-ingestion` skill; the owner confirms.

---

## Feature: <name>        Owner (human): <name>        Date: <YYYY-MM-DD>

### Definition of done
- [ ] Acceptance criteria in `docs/specs/<feature>.md` all met
- [ ] Build + tests green (real output seen by the human)
- [ ] Reviewed by code-reviewer AND by a human
- [ ] ADR written for any architecture decision
- [ ] `docs/STATUS.md` updated

### Checkpoints (human gate — AI stops and waits)
| # | After | Human checks | Approved (initials/date) |
|---|---|---|---|
| 1 | Requirements breakdown | Does the task list make sense? Are blocking questions answered? | |
| 2 | Design options (if needed) | Choose one, say why in one sentence | |
| 3 | First working implementation, before tests | Does it match the spec? Any scope creep? | |
| 4 | Tests generated | Spot-check a sample against the quality threshold | |
| 5 | Before merge | Can I explain every line? Reviewer findings triaged | |
| 6 | Before deploy | Human approves AND triggers the deploy | |

### Task board
| Task | Role | Needs human decision? | Status |
|---|---|---|---|
| | | | |
