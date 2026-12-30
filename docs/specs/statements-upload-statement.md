# Spec: Statements/UploadStatement (BR-01, BR-02)

Status: DRAFT by Claude on 2026-12-16 at the human's request. The human approves it (checkpoint 1 in `docs/PLAN.md`).
Brief: `docs/BRIEF.md` section A (BR-01, BR-02). Layouts: `samples/statements/README.md`.

## Update 2026-12-29 (end of Week 3)
DRAFT by Claude; covered by the same pending approval. Where it differs from the sections below, this update wins.

| Issuer | CSV | Excel | Text PDF |
|---|---|---|---|
| SBI | savings | - | savings |
| HDFC | savings, credit card | - | - |
| ICICI | savings, credit card | - | - |
| Axis | - | savings | credit card (**known defect**, see `docs/STATUS.md`) |
| DBS | savings | - | - |

- HDFC and ICICI layouts are told apart by their header row (ADR 0013).
- Optional form field `password` opens a protected PDF. It is used for that upload only and is never stored, logged or echoed (NFR-03).
- Every problem with the file is reported under `file`: empty, too large, unsupported file type, protected, scanned image, damaged,
  unknown layout, unreadable row, or no transactions found.
- Still not built: storage, accounts, encryption at rest, retention, audit, classification. The response always has `stored: false`.

## Scope (as first written, for SBI CSV)
An authenticated family member uploads one SBI savings-account CSV. The file is parsed to rows or rejected whole.
This is the Week 3 starting point: the upload endpoint, the `IStatementParser` port (ADR 0002), the duplicate and
internal-transfer keys (ADR 0004) and one parser. Nothing is stored yet.

**Out of scope:** storing the file or the transactions (needs a schema and a migration, which wait for human approval),
accounts and ownership, encryption at rest, the 2-month retention job, audit log, Excel and PDF parsers, the other four
issuers, password-protected PDFs, type detection, counterparties, categories, applying duplicate and transfer keys against
stored rows, and **tests for the parser** (written in Week 3, Session 1, Demo 1: requirement first, failing first).

## Endpoint
`POST /api/v1/statements` (requires an authenticated user), `multipart/form-data` with fields `issuer` (text) and `file`.

Response `200 OK`:
```json
{ "issuer": "Sbi", "fileName": "sbi_savings.csv", "rowsParsed": 22,
  "periodFrom": "2026-09-01", "periodTo": "2026-09-30", "stored": false }
```
Failures use ProblemDetails: 400 validation problem (bad issuer, wrong extension, empty or over 10 MB file, a parser rejection
under the `file` field), 401 unauthenticated, 409 caller has no family yet.

## Acceptance criteria
- **AC-1** A valid SBI CSV (`samples/statements/sbi_savings.csv`) returns 200 with the row count, first and last transaction date, `stored: false`.
- **AC-2** Amounts become signed integer paise (credit +, debit -); `1,20,000.00` is 12000000. No `double`, `float` or `decimal` anywhere (NFR-12).
- **AC-3** A file whose layout is not the SBI CSV, or with any unreadable row, is rejected whole with a reason that contains no narration text; no rows come back (BR-02).
- **AC-4** An unsupported issuer/format pair (for example Dbs PDF) returns 400 naming the pair; nothing is parsed.
- **AC-5** A caller without a family gets 409; an unauthenticated caller gets 401.
- **AC-6** Parsers sit behind `IStatementParser` and are registered in Infrastructure; adding one needs no change to `StatementService`.

## Keys (ADR 0004)
`TransactionKeys` holds the duplicate key and the transfer rules as pure functions. They are not wired to storage yet.

## Helpers for Week 3 tests
Two pure functions exist so Week 3 can test them without storage:
- `Domain/Finance/SavingsRate`: savings rate in basis points and a 20% target check (exact comparison, no income never meets it).
- `Application/.../DuplicateFilter.NewRows`: given the keys already known for an account, returns only the new rows. Re-upload gives none.
Neither is wired to the endpoint or to storage yet.

## Assumptions to confirm
- Maximum file size 10 MB (proposed).
- Account scope is `{userId}:{issuer}` until an Accounts slice exists.
- The savings target is 20%, inclusive; zero income does not meet it (owner to confirm).
- The upload validates in the service, not in an endpoint filter, because the request is built from a form rather than bound from a body.
