# ADR 0004: Keys that identify a duplicate row and an internal transfer

Status: **Accepted** as recorded in the BRD (section 14, decided in Week 2). Written up by Claude on 2026-12-16 at the human's request; the human confirms or edits. The matching tolerance (2 days) is a proposed number for the owner to confirm.
Date: 2026-12-16
Feature: BR-07; code in `KinAikya.Application.Features.Statements.TransactionKeys`

## Context
BR-07: skip duplicate rows across overlapping statements, and recognise transfers between family members' own accounts so
they are excluded from income and expense. `samples/statements/overlap_hdfc_savings_part2.csv` repeats the last 8 rows of
`hdfc_savings.csv` (with different reference numbers) and adds 5 new rows. Re-uploading any file must add zero rows.

## Decision
**Duplicate key** = SHA-256 of: account scope + date + signed paise + key narration + running balance (empty when the
statement has none) + an occurrence number. Key narration is the narration upper-cased, whitespace-collapsed, with every
run of 6 or more digits (UPI RRNs, UTRs, ACH ids) and every masked card number (`5612XXXXXX4233`) replaced by `#`.
- The bank's reference numbers are not part of the key: in the overlap sample the same transaction carries different
  numbers in the two files, and with them in the key none of the 8 repeated rows would match.
- Rows that are identical on all of those (two genuine equal payments on one day, on a statement with no balance column) get occurrence
  numbers 1, 2, 3 in file order, so they stay as separate rows and an overlapping statement repeating them yields the same keys.
- Until an Accounts slice exists, "account scope" is `{userId}:{issuer}`.

**Internal transfer** is recognised two ways:
1. A pair: a debit in one family account and a credit of the same amount in a different family account dated within 2 days (`TransactionKeys.TransferWindowDays`).
2. A single leg whose narration names another family member (for example `TRANSFER TO MEERA MENON HDFC A/C`), even if the other statement is not uploaded.
Credit-card bill payments are handled by the same pair rule (card payment received vs savings debit).

## Consequences
- Re-uploading the same file adds zero rows; overlapping statements add only new rows.
- Checked by script on the samples: of the 13 rows in `overlap_hdfc_savings_part2.csv`, 8 match `hdfc_savings.csv` and 5 are new, and the 19 rows of `hdfc_savings.csv` have 19 distinct keys. Not yet checked by a compiled test.
- Stripping digits is deliberately blunt. If a bank rewords an old row between downloads, the row would be seen as new; two real payments that differ only in a long reference number would collapse (the occurrence number keeps both when the balance is also equal, which it will not be on statements that have a balance column).
- Matching by amount and 2-day window can pair two unrelated equal amounts; matching names reduces but does not remove this. A reviewer should look at borderline matches.
- Open question for the owner: should two real equal payments on one day with no balance column be kept as two rows (the current choice) or flagged for review?
- This ADR is not wired to storage yet; storing rows and enforcing the key with a unique index needs a migration, which waits for human approval.
