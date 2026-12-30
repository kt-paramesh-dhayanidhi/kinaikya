# Evaluation: classification accuracy and the summary

Status: DRAFT by Claude on 2026-12-16 at the human's request. The **answer key `samples/statements/labels.csv` was labelled by Claude
from the narrations and must be reviewed by a person** before any accuracy number is quoted (the guide: "a human-labelled source").
Thresholds are the BRD's proposed numbers; the owner confirms them.

## What is measured
| Measure | Threshold | BRD source |
|---|---|---|
| Transaction type accuracy | at least 90% (proposed) | BR-03, NFR-06 |
| Category accuracy | at least 85% (proposed) | NFR-06 |
| Re-upload of the same statement | adds zero rows | BR-07 |
| Internal transfers excluded from income and expense | all 13 labelled rows | BR-07, BR-13 |
| 1,000-row import | under 60 seconds (proposed) | NFR-08 |

## The answer key
`samples/statements/labels.csv`: 115 rows over 9 files, columns
`file, row, date, narration, amount_paise_signed, expected_type, expected_counterparty, expected_category, internal_transfer`.
- `row` is the 1-based transaction row within the file, header and preamble excluded.
- Amounts are signed paise: credit +, debit -. On card statements a normal charge is a debit (-) and "Payment received ... Cr" is a credit (+).
- **Type is the payment channel visible in the narration** (UPI, NET_BANKING, AUTO_DEBIT, POS, ONLINE_CARD, ATM, CHEQUE, CHARGES_INTEREST, ACCOUNT_TO_ACCOUNT, OTHER). `ACCOUNT_TO_ACCOUNT` is used for a bank "TRANSFER TO <name>" line and for "payment received" on a card.
  A UPI payment to a family member is still type UPI. That a row is a transfer between family accounts is carried by `internal_transfer`, not by the type.
- **Counterparty is blank when the narration does not name one with confidence** (bare mobile-number VPAs, an auto-rickshaw, a temple, a cheque to an individual, `PAYU*XYZ SERVICES`) (BR-04).
- Categories come from the fixed list in the `indian-finance-domain` skill. `Rent` for the monthly UPI to K SURESH, `Education` for the school cheque and dance academy, and `Health` for the gym are judgement calls: **the reviewer should confirm them.**
- `overlap_hdfc_savings_part2.csv` rows 1 to 8 repeat the labels of `hdfc_savings.csv` rows 12 to 19 by design.
- Rows that are an internal transfer: 13 (see `samples/statements/README.md`).

## How to report (numbers, not adjectives)
Run the classifier over every labelled row and report, for each of type and category: overall accuracy, accuracy **per class**, accuracy **per issuer**,
and the sample size behind each figure. A single number can hide weak classes (ATM, cheque, auto-debit) and small samples.
Re-run after every change that could affect results (NFR-06). The human decides whether the bar is met; the AI proposes.

## Known weaknesses of this answer key
- 115 rows is small: several classes have fewer than 5 rows, so per-class numbers are indicative only.
- One synthetic family, one month (plus a few October rows).
- Labelled by the same assistant family that may later classify the rows; keep a human in the labelling loop.
- The "summary" half of this evaluation (the generated plain-language summary, BR-15 to BR-18) has no checks yet; that arrives in Week 7.
