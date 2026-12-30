# Prompt library: Week 3 (tester and debugger)

## Testing
| Purpose | Prompt | Built-in check |
|---|---|---|
| Criterion to tests | `Turn the <BR-ID> acceptance criterion into test names, then write them failing first.` | Failing run shown |
| Edge case hunt | `List edge cases for <area> that existing tests miss. Do not write code.` | A human picks which to keep |
| Test review | `Use a subagent to check whether these tests would fail if the implementation were wrong. Report tests that only mirror the code.` | Weak tests named |
| Regression | `Add a test that reproduces <bug>, show it failing, then fix it.` | Red, then green |
| Threshold check | `Run the labelled set and report accuracy overall and per class with sample sizes.` | Numbers, not adjectives |

Test integrity: add "do not change a test, a fixture or labels.csv; if you think one is wrong, stop and tell me why".

## Debugging
| Step | Prompt |
|---|---|
| Ranked hypotheses | `<file> parses with <symptom>. Reproduce with <command>. Do not fix anything yet. Give me three ranked hypotheses, the evidence for and against each, and the cheapest check for each.` |
| Cheapest check | `Run only the check for hypothesis <n>. Tell me what it proves or rules out.` |
| Root cause | `Ask why five times, from the symptom to the reason it was possible. Name the class of failure, not this row.` |
| Reset after two failures | `The invariant is <rule>. Two attempts failed: <a>, <b>. Write the failing test for the invariant first, then stop.` |

Example symptom: "`tests/Fixtures/tricky/axis_cc_wrapped.pdf` has the wrong sign on one row; reproduce with `dotnet test --filter AxisCreditCardPdf`".
Never ask for narrations, account numbers or passwords to be logged while debugging (NFR-03 to NFR-05).
