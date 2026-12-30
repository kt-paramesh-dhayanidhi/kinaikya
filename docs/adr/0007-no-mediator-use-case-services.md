# ADR 0007: Vertical slices with one use-case service per feature, no mediator

Status: **Accepted** as recorded in the BRD (section 14). Written up by Claude on 2026-12-16 at the human's request; the human confirms or edits.
Date: 2026-12-16
Referenced by: `CLAUDE.md` (Architecture rules), `.claude/skills/dotnet-clean-arch-slices/SKILL.md`

## Decision
Each feature is a folder under `Application/Features/<Area>/` with one `<Area>Service`, request records and validators.
Endpoints call the service and map its `Result`. There is no mediator library, no CQRS split and no catch-all service.

## Consequences
- Fewer moving parts and a direct call path that is easy to read and debug.
- Cross-cutting behaviour (validation, logging) is done with endpoint filters or inside the service, not mediator pipelines.
- A service that grows past about 8 methods is split by feature, not given a base class.
- How services reach the database is a separate question: ADR 0012.
