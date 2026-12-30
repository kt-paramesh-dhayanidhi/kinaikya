# ADR 0011: UTC timestamps stored as TEXT

Status: Proposed (drafted by Claude on 2026-12-16 at the human's request; the human accepts, edits or rejects)
Date: 2026-12-10 (decision made at checkpoint 1); recorded 2026-12-16
Feature: Families/CreateFamily (BR-19); applies to every timestamp in the schema

## Context
`CLAUDE.md` requires timestamps stored in UTC and displayed in IST (`Asia/Kolkata`). SQLite has no date type, and the
`efcore-sqlite` skill says to pick one representation (`long` ticks or text) in an ADR and never mix. SQLite also keeps no
`DateTimeKind`, so values read back are `Unspecified` unless something re-stamps them.

## Decision
- Timestamps are `DateTime` values with `Kind == Utc`, stored as SQLite TEXT using EF Core's default SQLite format.
  `DateTimeOffset` is not used.
- The domain rejects non-UTC input: `Family.Create` throws `ArgumentException`. `FamilyMember.Create` is internal and is
  only called from `Family.Create`, so it relies on that check rather than repeating it.
- A convention-level converter in `KinAikyaDbContext` refuses non-UTC values on write (throws `InvalidOperationException`,
  which EF Core wraps in `DbUpdateException`) and re-stamps `DateTimeKind.Utc` on read.
- Conversion to IST happens only at display time, never in storage.

## Stored format (verified 2026-12-16)
Checked by applying the real `InitialFamilies` migration to a temporary file database and saving through `KinAikyaDbContext`
(EF Core 10.0.16, Microsoft.Data.Sqlite), then reading the raw column with plain SQL:

| Saved `DateTime` (UTC) | Stored TEXT |
|---|---|
| 2026-12-10 04:30:00 | `2026-12-10 04:30:00` |
| 2026-12-10 04:30:00.1234567 | `2026-12-10 04:30:00.1234567` |

- The format is `yyyy-MM-dd HH:mm:ss.FFFFFFF`: a space instead of `T`, no `Z`, and the fraction is dropped when it is zero
  (trailing zeros trimmed). `typeof()` is `text`. `JoinedAtUtc` is stored the same way.
- This is the form SQLite's own date functions use, but it is not strict ISO-8601, and it is not fixed-width.
- Text ordering is still chronological: the date and time part is fixed-width, a value without a fraction sorts before
  the same second with one, and fractions compare digit by digit.
- Both values read back with `Kind == Utc` and equal to what was saved (full 100 ns precision).
- The API's JSON is unaffected: it serialises timestamps as ISO-8601 with `Z`, as the endpoint tests assert.
- The spec's schema table, `docs/PLAN.md` and the `KinAikyaDbContext` comment were aligned to this format on 2026-12-16.

## Consequences
- Values are readable in any SQLite tool and sort chronologically as text.
- No offset is stored, so the UTC guarantee rests on the domain checks and the converter. Both are covered by tests
  (`FamilyTests`, `FamilyServiceTests.Saving_a_non_UTC_timestamp_is_refused_by_the_converter_and_writes_nothing`).
- Changing a tracked entity's `DateTime` only in `Kind` is not detected as a change, because `DateTime` equality ignores `Kind`.
- Open: whether the converter also covers `DateTime?` properties. Check before the first nullable timestamp is added.
- Range filters on timestamps in queries must pass UTC values: the write guard most likely also applies to query parameters.
