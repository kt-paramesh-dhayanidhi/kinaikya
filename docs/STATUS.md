# Running status note

Update at the end of every session. A human (or `/carryover`) should be able to rebuild project state in under a minute.

## Where the project is (2026-12-29): end of Week 3, ready for Week 4
- **Families/CreateFamily (BR-19):** built, tested and reviewed.
- **Statements/UploadStatement (BR-01, BR-02):** CSV and Excel parsing work for all five issuers; SBI PDF works, including password-protected
  files; Axis credit card PDF is partly wrong (below). Uploads are parsed and checked, **not stored**.
- **Not started, by design:** classification, timeline, totals, stored transactions (Week 5). Login and the web app do not exist yet.

## Tests that fail on purpose
Do not change these tests to get a green build.

| Tests | Why | Goes green when |
|---|---|---|
| `AxisCreditCardPdfTests.Parse_AxisCreditCardPdf_WrappedNarrationsKeepDebitAndCredit` | Known defect, risk R-02; the Week 3 debugging exercise | The debugging exercise is done |
| `StatementUploadAllOrNothingEndpointTests`: `Upload_MalformedRowAfterValidRows...`, `Upload_MalformedLastRow...`, `Upload_AllRowsValid_PersistsEveryRow` | No transactions table | Storage exists; needs a human-approved migration |
| `StatementUploadImageOnlyPdfEndpointTests.Upload_ImageOnlyPdf_PersistsZeroTransactions` | Same | Same |
| `UploadStatementTests.PostStatement_AllRowsValid_StoresEveryRow` | Same | Same |

## Waiting on a human
- Sign the checkpoints for UploadStatement in `docs/PLAN.md` and approve its spec.
- Confirm or rewrite the CreateFamily merge justification in `docs/PLAN.md`.
- Accept, edit or reject ADRs 0010 and 0011 (Proposed); choose an option for ADR 0012 (Undecided).
- Review `samples/statements/labels.csv` before quoting any accuracy number: it was labelled by Claude.

## Known gaps and risks
- Dev header auth (`X-User-Id`) is gated only by environment name. Remove or guard it in the Login slice.
- Duplicate keys use the scope `{userId}:{issuer}`, which would mix a member's savings account and card. Fix with accounts (ADR 0013).
- `docs/KinAikya_BRD.md` links to two architecture images that are not in the repository.
- Nothing creates the local database at startup: without `dotnet ef database update` (run by a human) a POST returns 500 "no such table".
- SBI and Axis PDFs are rejected whole if they carry text outside the table, such as page footers. Real multi-page layouts are unknown.
- There is no parser or sample for SBI or DBS credit cards, or for an Axis savings PDF. BR-02 can be read as needing the cards: owner to confirm.
- PDF uploads are capped at 10 MB and 200 pages, but not by unzipped size.
- The guide numbers the Week 4 ADRs in two ways. Use 0003 (classification), 0008 (SQLite) and 0009 (model access): 0002 is taken.

## Decisions made (see `docs/adr/`)
- 2026-12-29: tell savings and card CSVs apart by header row (ADR 0013); use PdfPig for PDF text (ADR 0002).
- 2026-12-16: one family per user (ADR 0010, Proposed); UTC timestamps as TEXT (ADR 0011, Proposed); `.csproj` files keep CRLF.

## Session log 2026-12-29 (Claude, at the human's request)
- Restored the Week 2 and 3 code, the `InitialFamilies` migration and seven fixtures, unchanged, from the earlier Week 3 repository.
- Added its 11 uncommitted parser and upload test files, unchanged.
- Wrote the remaining parsers, the PDF password field, and tests that compare every sample row with `labels.csv`.
- Added the BRD, ADR template, prompt library, mistake catalog, intervention log and pull request template.

## Last verified
2026-12-29, on `week4/trainer-session1`:
- Build: 0 errors, 0 warnings. Tests: 218 run, 212 pass, 6 fail on purpose (table above): unit 18/18, integration 194/200.
- Format: clean. PdfPig 0.1.16: no known advisories.
- AI code review done; its confirmed findings are fixed and covered by `StatementNothingLostTests`. **Human review not done.**
- Not verified: the API run by hand, a real multi-page SBI or Axis PDF, a workbook actually re-saved by Excel, the web app (does not exist).
