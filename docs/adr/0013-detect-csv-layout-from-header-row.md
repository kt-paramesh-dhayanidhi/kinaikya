# ADR 0013: Tell savings and credit card CSVs apart by their header row

Status: Accepted
Date: 2026-12-29
Decided by: Paramesh Dhayanidhi (option chosen by the human; written up by Claude)
Requirements: BR-01, BR-02

## Context
HDFC and ICICI each issue two CSV layouts: savings account and credit card. The upload names an issuer and a file, and
`StatementService` picks one parser per issuer and format, so the second layout could never be reached.

## Options
| Option | Strengths | Weaknesses | What would make it fail |
|---|---|---|---|
| A. Detect from the header row | No API change; the member cannot pick wrongly | Relies on layouts keeping distinct headers | Two layouts of one issuer with the same header |
| B. Account-type field on the upload | Explicit | Changes the API and the spec; the member can pick wrongly | Members choosing the wrong type |
| C. Card products as separate issuers | Smallest code change | Mixes product type into the issuer list | Any rule that is per bank, not per product |

## Decision
Option A. Each layout keeps its own parser (ADR 0002) and declares its exact header row. `HeaderDetectingCsvParser` is registered
for HDFC and ICICI and hands the file to the parser whose header is present. The service and the port do not change.

## Consequences
- A new layout for these issuers is a new parser plus one entry in `DependencyInjection.cs`.
- A bank that renames a column has its file rejected with a reason, not misread.
- The result does not say which layout matched. ADR 0004's temporary account scope `{userId}:{issuer}` therefore puts a member's
  savings account and card in one scope. Resolve this with the Accounts slice, before duplicate keys are stored (Week 5).

## Revisit when
Two layouts of one issuer share a header row, or accounts are stored.
