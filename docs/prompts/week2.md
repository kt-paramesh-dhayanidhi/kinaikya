# Prompt library: Week 2 (developer and reviewer)

A good prompt has four parts: **context, constraint, check, output**. Replace the `<...>` parts. Add a prompt here once you have typed it
three times; if you run it every day, make it a command in `.claude/commands/`.

| Purpose | Prompt | Built-in check |
|---|---|---|
| Explore | `Explain how <area> works. Cite files. Do not edit.` | Citations you can spot-check |
| Plan | `Plan the slice for <BR-ID>. List files to change, tests, and open questions. Do not edit.` | Plan compared with the acceptance criterion |
| Implement | `Implement <BR-ID> per the approved plan. Keep to the slice. Run dotnet test and show the output.` | Test output |
| Test | `Add tests for the <BR-ID> acceptance criterion, including edge cases. Name each test after the criterion.` | Failing first |
| Review | `Use a subagent to review this diff against <BR-ID> and NFR-01 to NFR-03. Report correctness and security gaps only. Skip style.` | Findings cite file and line |
| Explain | `Explain this change as if briefing the product owner. List anything you assumed.` | Assumptions surfaced |
| Pull request | `Create a pull request. Highlight risks and anything not covered by tests.` | Risk list read by a human |

Ready-made commands: `/new-slice <Area/UseCase>` and `/review-slice`.

## Worked example
Vague: "fix the login bug".
Better: "Login fails with 401 after 15 minutes although the refresh token is valid (context). Refresh tokens must rotate, NFR-01; change only the
auth slice (constraint). Write a failing test first, then fix, then run dotnet test (check). Return the cause and the test output (output)."
