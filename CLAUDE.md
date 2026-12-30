# KinAikya — Project Memory

A household finance hub for Indian families. No bank/UPI integration: members upload statements (CSV, Excel, text PDF) from
SBI, HDFC, ICICI, Axis and DBS; a model types and categorises each transaction; a wizard captures holdings; the app shows a
transaction timeline, family vs individual views, month-on-month dashboards and a generated summary. Training app only, synthetic data.
Full product brief: `docs/BRIEF.md`; full requirements: `docs/KinAikya_BRD.md` (read the relevant section only — do not load a whole file into context).

## Stack
- Backend: .NET 10 Web API, Clean Architecture, DDD, vertical slices with use-case services (no mediator), FluentValidation, AutoMapper, Serilog, JWT
- DB: SQLite + EF Core (code-first migrations)
- Frontend: Angular (latest stable), Angular Material, RxJS, Signals, standalone components, PWA
- Tests: xUnit, FluentAssertions, integration tests (WebApplicationFactory)

## Layout
```
KinAikya.sln
src/KinAikya.Domain          entities, value objects, domain events (no dependencies)
src/KinAikya.Application     vertical slices: Features/<Area>/ (<Area>Service, request records, validators, DTOs)
src/KinAikya.Infrastructure  EF Core, SQLite, repositories (only if needed), external clients
src/KinAikya.Api             controllers/minimal endpoints, auth, DI wiring
src/kinaikya-web             Angular app
tests/KinAikya.UnitTests
tests/KinAikya.IntegrationTests
samples/statements          synthetic statements for 5 issuers + labels.csv (accuracy test set)
tests/Fixtures/tricky       wrapped narrations, password-protected PDF, image-only PDF (see its README)
```

## Commands
- Build: `dotnet build KinAikya.sln`
- Test: `dotnet test KinAikya.sln`
- Format: `dotnet format KinAikya.sln`
- Web: `cd src/kinaikya-web && npm ci && npm start`
- Web tests: `cd src/kinaikya-web && npm test -- --watch=false`

## Architecture rules (always)
- Dependencies point inward: Api -> Application -> Domain. Infrastructure implements Application interfaces.
- Vertical slices: one folder per feature with one `<Area>Service`. No catch-all service and no mediator (ADR 0007).
- Endpoints stay thin: call the service method, map the Result. No logic in endpoints or controllers.
- Validation lives in FluentValidation validators, run by an endpoint filter.
- Money is `long` paise inside a `Money` value object. Never `double`/`float`. Never SQLite REAL for money.
- Timestamps are stored UTC; displayed in IST (`Asia/Kolkata`).
- The transaction timeline is a read model over `Transaction` rows (see the `transaction-timeline` skill). Dashboards and the summary read pre-computed monthly totals, never raw files.
- Statement files are retained 2 months then removed by a logged job; members cannot delete files or transactions. Internal transfers between family accounts are excluded from income and expense. Duplicate rows are never re-imported.
- AI: only masked text goes to a model (no names, account numbers, phone numbers, VPAs). Rules first, model only for what rules cannot settle. All AI calls go through `IAiClient`; tests use a fake. The summary cites figures from our own calculations; the model never does arithmetic. No named products, always a visible disclaimer.

## India conventions
- Display currency as `₹1,00,000` (en-IN grouping, lakh/crore). Never `$` or western grouping.
- Supported issuers: SBI, HDFC, ICICI, Axis, DBS. UPI app is inferred best-effort from the narration (PhonePe, Google Pay, Paytm, BHIM); if the narration does not show it, leave it blank.
- Financial year April–March. Accepted rules of thumb (savings 20%, emergency fund 6 months, EMIs under 40%, term cover 10–15x income, health floater at least ₹10 lakh) live in the `indian-finance-domain` skill.
- Roles: FamilyAdmin, AdultMember, Senior, Child. Seniors get a simplified, large-font view.

## Working agreement (human-in-the-loop)
- Explore -> Plan -> Implement -> Verify -> Commit. Use plan mode for anything multi-file or unfamiliar.
- Before saying "done": run build and tests and report the actual result. Say what you did NOT verify.
- Do not add features, packages or abstractions that were not requested. Flag them instead.
- Architecture decisions are the human's. Present 3 genuinely distinct options with trade-offs; do not pick.
- Never: deploy, `git push`, edit anything under `Migrations/` without explicit approval, commit secrets,
  read `.env` files. API keys come from environment variables or user-secrets only.
- A reviewer's or debugger's output is a candidate, not a verdict. Check it against the code.

## Test integrity (always)
- Never weaken, skip, delete or rewrite a test, a fixture, an expected-output file or `labels.csv` to make a build pass. Fix the code.
- A failing test is a question: is the code wrong, the test wrong, or the requirement unclear? Only a human answers the last two.
- Tests come from the acceptance criterion (BRD or spec), not from the code under test. Show a new test failing for the right reason before implementing.
- Enforced for `tests/Fixtures/**` and `samples/statements/**` by deny rules and a PreToolUse hook (`.claude/hooks/protect-fixtures.js`). A shell redirect can still bypass them, so do not write there with Bash either. New fixtures are added by a human; the `tester` agent builds test data in code instead.

## Intervention rules (when a human steps in)
1. **Rule of Two:** after two failed attempts at the same problem, stop; reset with `/rewind` or `/clear` and a better prompt. Ask for the root cause; do not patch the symptom for one fixture.
2. **Evidence:** nothing is fixed until the reproducing test passes and a human has seen the command and its output.
3. **Blast radius:** stop for a human when a change touches authentication, data isolation, schema, secrets or money handling.
4. **Scope:** stop when the diff touches files outside the agreed slice.
5. **Test integrity:** tests and fixtures change only with explicit human approval.
6. **Time-box:** fifteen minutes without progress means change the approach, not one more try.
7. **Cost:** cap turns in unattended runs (`--max-turns`) and check `/usage`.

Prompt library: `docs/prompts/`. Known AI failure patterns: `docs/mistake-catalog.md`.

## The AI team (subagents in `.claude/agents/`)
backend-dev · code-reviewer · tester · debugger
Use them by name ("use the code-reviewer agent on this diff"). Skills in `.claude/skills/` hold the how-to. More team members arrive in later weeks.

## Session hygiene
- `/clear` between unrelated tasks. After two failed corrections on one issue, `/clear` and re-prompt sharper.
- At the end of a session, update `docs/STATUS.md`. At the start of a new one, re-read `docs/STATUS.md` (a `/carryover` command arrives in Week 5).
