# ADR 0002: A parser per bank behind `IStatementParser`

Status: **Accepted** as recorded in the BRD (section 14, decided in Week 2). Written up by Claude on 2026-12-16 at the human's request; the human confirms or edits.
Date: 2026-12-16
Feature: Statements/UploadStatement (BR-01, BR-02), `docs/specs/statements-upload-statement.md`

## Context
Five issuers (SBI, HDFC, ICICI, Axis, DBS) print statements in different layouts: different header rows, date formats
(`1 Sep 2026`, `01/09/26`, `01-09-2026`), amount shapes (separate Debit and Credit columns, a signed column, a trailing `Cr`),
and formats (CSV, Excel, text PDF). The BRD rates "layouts vary widely; PDF extraction fails or misreads columns" (R-02)
as high likelihood and high impact. `samples/statements/README.md` lists the layouts.

## Decision
One parser class per issuer and file format, each implementing `IStatementParser` (`Issuer`, `Format`, `Parse(Stream)`).
Parsers are registered in `Infrastructure/DependencyInjection.cs`; `StatementService` picks the one matching the request's
issuer and file extension. A parser either returns every row or rejects the whole file with a reason (BR-02: nothing half-imported).
Amounts leave a parser as signed integer paise.

Rejected alternative: one generic column mapper driven by configuration (a header-to-field map per bank).

## Consequences
- A new issuer or format is a new class plus one registration line; the service and the other parsers do not change.
- A layout change at one bank breaks one parser, and its tests say which.
- More code than a mapper, and some duplication between parsers (for example CSV reading). Shared helpers are allowed; a shared "universal" parser is not.
- Wrapped narrations and swapped columns (R-02) are a per-parser risk, so every parser needs fixtures including a wrapped-narration one (Week 3).
- Reject reasons must not contain narrations or account numbers.
- PDF text is extracted with PdfPig 0.1.16 (Apache-2.0), approved by the human on 2026-12-29. Excel is read with the base class library.
- An issuer with two CSV layouts (savings and credit card) is handled by ADR 0013.
