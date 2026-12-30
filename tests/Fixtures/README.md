# Test fixtures (synthetic only)

Everything here is made up. Never put a real statement in this repository (BRD rule, NFR). These files are the
**answer key** for parser tests: they are protected from AI edits (see `CLAUDE.md`, "Test integrity", and the
`protect-fixtures` hook in `.claude/settings.json`). A human changes them, on purpose, and says why in the commit message.

The normal sample statements live in `samples/statements/` (with `labels.csv`). This folder holds the "tricky" set from
the Week 3 trainer guide.

## tricky/
| File | What it is | Expected behaviour |
|---|---|---|
| `sbi_wrapped_narration.csv` + `.expected.csv` | SBI CSV where three narrations are wrapped onto two lines inside quotes | 5 rows; each line break becomes one space; amounts and balances as in the expected file |
| `axis_cc_wrapped.pdf` + `.expected.csv` | Axis credit card text PDF, separate Debit and Credit columns; rows 12 and 13 wrap onto a second line | 16 rows; row 12 is a debit, row 13 a credit (the R-02 pattern: a wrapped line must not shift the columns) |
| `sbi_savings_text_password_protected.pdf` | `samples/statements/sbi_savings_text.pdf`, encrypted | Opens only with the password `synthetic-pw-1234` (used once, never stored or logged, BR-02). Without it: a clear rejection, nothing imported |
| `image_only_must_reject.pdf` | Copy of `samples/statements/bad_scanned.pdf`, no text layer | Rejected with a reason; nothing half-imported (BR-02) |

Also part of the tricky set, kept where they are:
- **Two overlapping periods:** `samples/statements/hdfc_savings.csv` and `overlap_hdfc_savings_part2.csv` (8 repeated rows, 5 new). Uploading both adds 19 + 5 = 24 unique rows, not 32; re-uploading either file adds zero rows (ADR 0004).
- **Transfer between family members' accounts:** SBI "TRANSFER TO MEERA MENON HDFC A/C" 25,000 on 5 Sep and HDFC "NEFT CR ... RAVI MENON" 25,000 on 5 Sep (and the other pairs listed in `samples/statements/README.md`).

## Conventions
- Expected files use signed paise (credit +, debit -) and ISO dates.
- Expected narrations have line breaks collapsed to a single space.
- The `.expected.csv` files were produced from the same data that generated each fixture and then read by a person's eyes: **a human must confirm them** before they are used to grade anything.
