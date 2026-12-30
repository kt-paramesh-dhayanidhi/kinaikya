# AI mistake catalog

Recurring ways AI-written code goes wrong, and the check that catches each. Add a row when you meet a new pattern, with a real example.

| Pattern | KinAikya example | Detect | Prevent |
|---|---|---|---|
| Hallucinated API or package | A method the PDF library does not have | The build | Pinned versions; build after each edit (hook) |
| Plausible but wrong domain logic | Financial year read as January to December; NEFT typed as UPI | Tests from BRD examples | `indian-finance-domain` skill |
| Wrong primitive | Money as `double` | Review; paise tests | `Money` value object (NFR-12) |
| Absence defect | No family filter, no audit entry | Trace each requirement; cross-family test | Review for what is missing (NFR-02, NFR-07) |
| Sensitive data leakage | PDF password or narration in a log or error | Read log lines and reject reasons | Masking; no raw rows in messages (NFR-03, NFR-04) |
| Scope creep | An unrequested delete endpoint | Compare the diff with the approved plan | Small slices; explicit exclusions |
| Tautological test | A test that mocks the parser it tests | Break the code on purpose | Write tests from the criterion |
| Confident false success | "All tests pass" with no run | Ask for the command and output | Evidence rule |
| Lost instruction | A rule forgotten in a long session | Spot check | `CLAUDE.md`; `/clear` between tasks |
| Injection from content | A narration that says "ignore previous instructions" | Hostile samples | Treat content as data; no tools while classifying |
| Invented traceability | A comment citing BR-24 (the BRD ends at BR-23) | Check every cited ID exists | Review checklist |

## Seen in this repository
| Date | Pattern | What happened | Check added |
|---|---|---|---|
| 2026-12-29 | Absence defect | New parsers accepted a row with too many cells, so an unquoted `3,299.00` was read as ₹3. All existing tests passed; a separate reviewer found it | `StatementNothingLostTests` |
| 2026-12-29 | Wrong fact in a document | The upload spec said the SBI sample has 21 rows; it has 22 | `SampleStatementLabelTests` compares every row with `labels.csv` |
