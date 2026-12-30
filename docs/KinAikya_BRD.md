# KinAikya — Business Requirements Document

21 October 2026 · Paramesh Dhayanidhi

## 1. Document control and purpose

This BRD states what KinAikya must achieve for the business and its users; specifications, backlog and architecture decisions trace back to it.

| Field | Value |
| --- | --- |
| Document | Business Requirements Document, KinAikya (household finance hub) |
| Status | Issued |
| Date | 21 October 2026 |
| Revision | 22 November 2026: architecture decision updated (section 13); solution architecture and ADR list added as section 14; contents page added |
| Author | Paramesh Dhayanidhi, Kalpita Technologies |
| Business owner | Kalpita Technologies. The product is a training reference app only. |
| Audience | Product owner, engineering leads, App Engineering L&D, trainers |
| Related artefacts | Product brief (docs/BRIEF.md), AI-First starter kit, AI-First Developer Training Programme guides |


Requirements are numbered (BR for business, NFR for non-functional) so they can be traced to specs, tests and ADRs. Targets marked *proposed* are starting points for review, not agreed commitments.

### Capability map

| # | Capability | Where addressed |
| --- | --- | --- |
| 1 | Business context and problem statement | Section 3 |
| 2 | No direct API integration of UPI or bank accounts | Sections 2, 5, 9, 10; all data enters by upload or wizard |
| 3 | Individuals upload bank and credit card statements (CSV, Excel, PDF); a model identifies transaction type, derives data and finds the category | BR-01 to BR-07 |
| 4 | A wizard first lists what the user holds (insurance, savings, loans and so on), then asks only the relevant questions | BR-08 to BR-10 and the wizard question sets |
| 5 | User roles | Section 6 |
| 6 | Transaction timeline, individual versus group comparison, family income versus expense, month-on-month dashboards with duration filters | BR-11 to BR-14 |
| 7 | Generated summary: what looks good or not, where to improve, what is missing (such as health or term insurance) | BR-15 to BR-18 |


Supporting features (goals, budgets, insurance and EMI alerts, health score) follow in later releases.

## 2. Executive summary

KinAikya, the household finance hub, is a web application (mobile first, PWA-ready) that gives an Indian household one clear financial picture. Families open it to see where the family's money came from, where it went, how healthy it is and what is missing.

Data gets in without any bank or UPI connection. There are no direct integrations with banks, cards or UPI providers. Each family member uploads their own bank or credit card statements (CSV, Excel or PDF). A model reads every line, identifies the type of transaction (UPI, net banking, account to account, card at a shop, online card payment, ATM, auto-debit and others), derives the merchant, date and amount, and assigns a spending category. A guided wizard then asks the family what they hold, such as health or vehicle insurance, savings, investments and loans, and asks only the questions that apply to each selection.

From this the app builds a transaction timeline, compares individuals with the group, shows whole-family income against expense, and offers month-on-month dashboards with duration filters. It finishes with a plain-language summary that says what looks good and what does not in spending and savings trends, where spending or saving can improve for a better lifestyle, and which protection or investments appear to be missing.

Three ideas set it apart from a generic budgeting app:

- **Family as the unit.** Finances are viewed across members, with roles and a household cash flow, not only per individual.
- **Statements in, understanding out.** No account linking; the model does the reading, classifying and explaining.
- **Indian context built in.** UPI-aware transaction typing, insurance and loan questions that match Indian products, lakh/crore formatting and the April to March financial year.

KinAikya is a training application only, with synthetic data and no public launch planned. It is the reference application for the AI-First Developer Training Programme, built by developers who direct an AI team (analyst, architect, developers, reviewer, tester, debugger, documenter, DevOps) with a human decision at every checkpoint. That is why Release 1 is a deliberately small slice of the full vision (section 5).

## 3. Business context and problem statement

Indian household money is shared and fragmented, but most personal-finance tools treat one person's accounts as the whole picture. The problems below are hypotheses from the product brief and should be validated with household interviews before Release 2.

| Problem | Impact on the household | KinAikya response |
| --- | --- | --- |
| Money is spread across several members, banks and cards | Nobody knows the family's true cash flow | Per-person statement upload merged into one family view |
| Spend is high-volume and low-value, with messy narrations (UPI references, POS codes) | Spending leaks go unnoticed; categories are guesswork | Model-based transaction typing, merchant detection and categorisation |
| Bills, renewals and fees arrive on different dates | Missed premiums, late fees, lapsed cover | Transaction timeline; renewal dates captured in the wizard |
| Families do not know what cover or savings they lack | Under-insured, under-invested, exposed in emergencies | Holdings wizard plus gap detection in the summary |
| Trends are hard to see in raw statements | Overspending and low savings go unnoticed for months | Month-on-month dashboards and a written summary of trends |
| Advice is generic and English-only | Low trust and adoption | Summary grounded only in the family's own figures; more languages as future work |


The opportunity is a single, trusted family view that needs nothing more than the statements people already download from their banks.

## 4. Business objectives and success metrics

Success has two tracks: the product delivers a family view people return to, and the build proves the AI-first development model. All targets are proposed and need owner sign-off.

| ID | Objective | Measure | Proposed target |
| --- | --- | --- | --- |
| OBJ-1 | Turn statements into usable data | Transactions assigned a type and category without manual correction, on a test set of real statements | At least 90% |
| OBJ-2 | Make upload painless | Median time from first upload to a populated dashboard | Under 5 minutes |
| OBJ-3 | Capture the family's holdings | Families completing the wizard after onboarding | At least 70% |
| OBJ-4 | Give one family picture | Families with 2 or more members whose dashboard shows combined income and expense | At least 90% of onboarded families |
| OBJ-5 | Trustworthy summary | Summary statements whose figures trace to the family's own data | 100% |
| OBJ-6 | Reveal protection gaps | Families shown at least one gap or improvement suggestion they rated useful | At least 60% |
| OBJ-7 | Fast, responsive experience | Dashboard API response, 95th percentile | Under 300 ms |
| OBJ-8 | Prove the AI-first model (training) | Participants who ship a working feature at the Week 8 capstone, each able to explain where they intervened | 100% |


## 5. Scope

The full vision is now centred on statements, the wizard, family dashboards and the summary. Release 1 is a slice small enough to build and teach; the rest is staged behind it.

### In scope by release

| Release | Content | Notes |
| --- | --- | --- |
| Release 1: demo slice | Walking skeleton and login, family and roles, statement upload (CSV, Excel, PDF), transaction typing and categorisation, transaction timeline, family income vs expense | Built with the AI team in training Weeks 2 to 7 |
| Release 2: insight | Holdings wizard, individual vs group comparison, month-on-month dashboards with duration filters, generated summary | Participants choose capstone items from here in Week 8 |
| Release 3: supporting features | Goals, budgets, insurance renewal alerts, Financial Health Score | Use the same transaction and holdings data |
| Future | Copilot chat, additional languages, optional live bank or UPI integrations | Schema and interfaces kept ready |


### Out of scope

- Direct API integration with banks, cards or UPI providers (this product has none).
- Moving money or initiating payments; KinAikya reads and organises, it does not transact.
- Regulated investment, tax or insurance advice and product sales or named product recommendations.
- Scanned or image-only PDF statements, and real family data; the product is for training and uses synthetic data.
- Production hosting, scaling beyond SQLite and multi-region deployment.
- Native mobile apps; the web app is mobile first and PWA-ready.

## 6. Stakeholders and user personas

Four user roles drive the product, and each sees a different slice of the family's data.

### User roles

| Role | Who they are | What they need | Visibility and permissions |
| --- | --- | --- | --- |
| Family Admin | Typically the household's main earner or finance lead | Create the family, invite members, set permissions, see everything | Full family data; manages members and roles |
| Adult Family Member | Spouse or working adult | Track expenses, join budgets, view family goals | Own accounts plus shared family views |
| Parent / Senior Citizen | Aging parent | A simple, large-font view; medical expense and pension tracking | Simplified view of own data; shared medical and insurance items |
| Child / Teen | School or college child | Allowance tracking and savings goals | Own allowance and goals only; no family-wide balances |


### Internal stakeholders

| Stakeholder | Interest |
| --- | --- |
| Kalpita Technologies, business owner and approver of each release | Scope, priorities, acceptance of each release |
| App Engineering L&D, Kalpita Technologies | Using the build as the AI-First Developer Training reference app |
| Trainers | A stable, rehearsed demo repository and starter kit |
| Training participants (App Engineering Team) | A realistic codebase to direct an AI team on |
| Privacy and disclaimer check (trainer) | Privacy, consent, data protection, AI-advice boundaries |


## 7. Business requirements

Requirements are grouped by the flow a family follows: bring statements in, tell the app what you hold, see the picture, read the summary. Priority uses MoSCoW for Release 1: Must (in the demo slice), Should and Could (Release 2 or 3), Won't (not planned).

### A. Statement ingestion and classification

| ID | Requirement | Priority | Acceptance criterion |
| --- | --- | --- | --- |
| BR-01 | Each member uploads bank account or credit card statements as CSV, Excel or text-based PDF, linked to a named account and owner; no direct bank, card or UPI integration; supported issuers are SBI, HDFC, ICICI, Axis and DBS | Must | A member uploads a statement of each format; the upload is logged with file name, account, period and row count; the file is kept for 2 months, then removed automatically |
| BR-02 | Read the file and extract date, narration, debit or credit, amount and balance; handle the layouts of the five supported issuers and password-protected PDFs (password used once, never stored); reject scanned or image-only PDFs and other unreadable files with a clear message | Must | Sample statements for each of SBI, HDFC, ICICI, Axis and DBS (accounts and credit cards) are parsed; an image-only or unreadable file is rejected with a reason and nothing is half-imported |
| BR-03 | Identify the transaction type: UPI, NEFT/IMPS/RTGS (net banking), account to account, card at a shop (POS), online card payment, ATM, cheque, auto-debit/standing instruction, charges and interest, other | Must | Each transaction carries one type; on the test set at least 90% match a human label |
| BR-04 | Derive details from the narration: counterparty or merchant, UPI app where the narration shows it, reference, and recurring flag | Must | A merchant seen 3 or more times at a similar amount is flagged recurring; unknown values stay blank, never guessed |
| BR-05 | Assign a spending or income category from a fixed list (for example food, groceries, rent, utilities, transport, health, education, shopping, entertainment, EMI, insurance, investment, salary, other); show a confidence level | Must | Each transaction has one category; low-confidence items are queued for the member to confirm |
| BR-06 | Let members correct a type or category, and apply the correction to similar transactions from then on | Must | After one correction, later matching transactions take the corrected category |
| BR-07 | Data hygiene: skip duplicate rows across overlapping statements; recognise transfers between family members' own accounts and exclude them from income and expense | Must | Re-uploading the same statement adds zero rows; a transfer between two family accounts is not counted as spend |


### B. Holdings wizard

| ID | Requirement | Priority | Acceptance criterion |
| --- | --- | --- | --- |
| BR-08 | First step lists what the person may hold or have bought: health insurance, term life insurance, other life insurance, vehicle insurance, home insurance, savings accounts and deposits, mutual funds and stocks, retirement and provident funds, gold and property, loans (home, vehicle, personal, education), credit cards | Should | The member ticks any number of items, or "none", and can return to change the selection |
| BR-09 | After selection, ask only the questions that apply to each ticked item (for example sum insured, premium, renewal date and covered members for health insurance; outstanding amount, EMI, rate and end date for a loan) | Should | Unticked categories produce no questions; every ticked category produces its own short question set; answers can be saved and finished later |
| BR-10 | Store answers per member and for the family, with the date entered; remind the member to refresh them periodically | Should | Answers appear in the profile and feed the summary; a refresh reminder is shown after an agreed interval |


### C. Timeline, comparison and dashboards

| ID | Requirement | Priority | Acceptance criterion |
| --- | --- | --- | --- |
| BR-11 | Transaction timeline: all family transactions in date order with grouping by day, search, and filters by member, account, type, category and amount | Must | Filters and search narrow the list correctly; pages load in under 300 ms |
| BR-12 | Individual vs group comparison: one member's income, expense and savings against the family total and against other members | Should | Selecting a member shows their share of family income, expense and category mix |
| BR-13 | Whole-family income vs expense view with savings and savings rate | Must | Totals equal the sum of included transactions; internal transfers are excluded |
| BR-14 | Month-on-month dashboards (income, expense, savings, top categories, transaction types) with duration filters: last 1, 3, 6 and 12 months, financial year, calendar year and a custom range | Should | Changing the filter updates every widget; figures reconcile to the timeline for the same range |


### D. Generated summary

| ID | Requirement | Priority | Acceptance criterion |
| --- | --- | --- | --- |
| BR-15 | What looks good and what does not in spending and savings trends (for example savings rate rising or falling, category growth, irregular large spends) | Should | Each statement cites the figures and period it is based on |
| BR-16 | Where spending or saving can improve for a better lifestyle, with estimated monthly effect | Should | Each suggestion names a category, a figure from the family's data and a practical action |
| BR-17 | Missing parts: gaps such as no health cover, no or low term cover, no emergency fund, no investments or retirement saving, based on wizard answers and income | Should | A gap appears only when the data supports it; cover levels are compared to stated rules of thumb, not product advice |
| BR-18 | Summary can be generated for an individual, a member comparison or the whole family, and for a chosen duration; shows a disclaimer and the data date | Should | Re-running on unchanged data gives the same findings; the disclaimer is always visible; no named products are recommended |


### E. Supporting capabilities

| ID | Requirement | Priority | Acceptance criterion |
| --- | --- | --- | --- |
| BR-19 | Family and roles: create a family, invite members, assign one of the four roles (section 6) and scope what each can see | Must | An admin invites a member and assigns a role; role views match the permissions table |
| BR-20 | Goals: family goals with required monthly saving and progress | Could | A goal shows percent complete and projected date |
| BR-21 | Budgets: monthly limits per category with alerts | Could | Crossing a threshold raises an alert |
| BR-22 | Insurance renewal reminders from wizard dates | Could | Reminders at 60, 30 and 7 days before renewal |
| BR-23 | Financial Health Score from 0 to 100 using savings rate, emergency fund, insurance cover, debt ratio and goals | Could | Score and component breakdown shown; boundary values tested |


### Accepted rules of thumb for the summary

These are the values the summary's gap checks use. They are general planning guides, not advice, and Kalpita Technologies has accepted them.

| Check | Proposed rule |
| --- | --- |
| Savings rate | At least 20% of income saved or invested |
| Emergency fund | 6 months of essential expenses in easily accessible savings |
| Health insurance | Cover for every family member; family floater of at least Rs 10 lakh (higher in large cities) |
| Term life insurance | For each earner, cover of about 10 to 15 times annual income while others depend on that income |
| Loan burden | All EMIs under 40% of monthly income |
| Retirement and investments | A regular monthly investment or provident contribution exists |


Copilot chat and additional languages are future work (section 5). All user text is externalised from the start so languages can be added later.

## 8. Non-functional requirements

These turn the expectations for security, speed, accessibility and mobile use into testable statements. Items marked proposed are the author's suggestions.

| ID | Area | Requirement | Measure |
| --- | --- | --- | --- |
| NFR-01 | Authentication | JWT access tokens with rotating refresh tokens; role-based authorization for the four roles | Access token lifetime 15 minutes (proposed); refresh tokens stored hashed |
| NFR-02 | Data isolation | A family can never read or change another family's data; a member sees only what their role allows | Automated tests prove cross-family requests return 403 or 404 |
| NFR-03 | Statement handling | Uploaded files are checked for type and size and stored encrypted; members cannot delete files; each file is removed automatically after 2 months; statement passwords are never stored or logged | Retention job removes files older than 2 months and logs each removal; no delete option for files in the interface |
| NFR-04 | Data protection | Account numbers and policy numbers encrypted at rest and masked on screen; no secrets in code or logs | Verified by review checklist and automated secret scan |
| NFR-05 | AI data minimisation | Names, account numbers, phone numbers and VPAs are masked before text is sent to an AI model | Test that a sample statement sent for classification contains no unmasked identifiers |
| NFR-06 | Classification quality | Transaction type and category accuracy is measured on a labelled set of real-format statements and re-checked on every change | At least 90% type accuracy and 85% category accuracy (proposed); results reported per release |
| NFR-07 | Audit | Log sign-in, permission changes, uploads, deletions and access to another member's data | Every listed action produces a log entry with actor and time |
| NFR-08 | Performance | Dashboards and timeline use pagination and pre-computed monthly totals; a typical statement imports quickly | API response under 300 ms at the 95th percentile; 1,000-row statement processed in under 60 seconds (proposed) |
| NFR-09 | Accessibility | WCAG compliance and a senior-friendly mode with large fonts | WCAG 2.2 level AA (proposed); senior mode base font 20 px or larger |
| NFR-10 | Mobile | Mobile-first responsive PWA | App installable; dashboards usable at phone width |
| NFR-11 | Localisation | All user-facing text externalised | No hard-coded UI strings; English complete in Release 1 |
| NFR-12 | Currency and time | Rupee amounts in lakh/crore format; times in IST, stored in UTC; financial year April to March | Money stored as integer paise; no floating-point money |
| NFR-13 | Maintainability | Clean Architecture with vertical slices, automated tests on business rules | Tests for every parser, classification rule and dashboard total |


## 9. Regulatory, privacy and compliance considerations

KinAikya is a training application and runs on synthetic data, so none of the items below is a launch gate today. This section records what would become mandatory if the product were ever opened to real families, and what the training build should still demonstrate; it is not legal advice and is written from general knowledge, not a reviewed legal opinion.

| Area | Consideration | Business requirement |
| --- | --- | --- |
| Digital Personal Data Protection Act, 2023 | Consent, purpose limitation, and special rules for children's data (verifiable parental consent) | Before any real-user launch, record consent per member before a statement is uploaded; a member uploads only their own statements; Child role created by a Family Admin with parental consent; support access and deletion requests |
| Sensitive documents | Statements reveal salary, health spend, debts and relationships | Role-scoped visibility: a member's statement lines are visible to others only as the member allows; family totals show without line detail by default |
| No direct integrations | Without feeds, accuracy depends on the files supplied | State clearly that figures come from uploaded statements and may be incomplete if statements are missing |
| RBI Account Aggregator framework | The regulated, consent-based route to bank data if integrations are added later | Any future integration uses licensed Account Aggregators |
| Insurance (IRDAI) | Policy tracking and gap hints are not insurance distribution | KinAikya states typical cover rules of thumb; it does not sell, recommend or broker products |
| Investment and financial advice (SEBI) | Regulated advice requires registration | Summary gives general, educational observations from the family's data with a visible disclaimer; no named funds, stocks or insurers |
| Data residency and security | Financial and personal data stored in a controlled location | Hosting region decided in an ADR (synthetic data only in training); encryption and audit per NFR-03, NFR-04 and NFR-07 |
| AI use | Statement text and facts are processed by an AI model | Mask identifiers before sending (NFR-05); send the minimum needed; no API keys in code; review model provider terms before production |


## 10. Assumptions, constraints and dependencies

Release 1 is shaped by a fixed technology stack, a short training calendar and tool access that was still under review when this was written.

### Assumptions

- There is no direct API integration with banks, cards or UPI providers; every transaction comes from an uploaded statement.
- Members can download statements from their bank or card portal in CSV, Excel or text-based PDF form. Scanned image PDFs are not supported.
- Statements show enough narration text to identify transaction type and counterparty; where they do not, the app marks the item as unknown rather than guessing.
- An AI model can be used to classify transactions and write the summary, subject to the privacy controls in sections 8 and 9; model options are listed below.
- Demo data is synthetic, in realistic statement layouts; no real family data is used in training.
- The demo slice (section 5) is accepted as Release 1, with other features delivered later or as capstone items.
- Participants have Claude access and the .NET 10 SDK, Node and Angular CLI available.
- Uploaded statement files are kept for 2 months and cannot be deleted by members. Transactions read from a file stay after the file is removed and cannot be deleted either.
- The product is free to use for now; there is no revenue model in scope.

### Constraints

- Technology: Angular with Angular Material, .NET 10 Web API, Clean Architecture with vertical slices and one use-case service per feature, FluentValidation, AutoMapper, Serilog, SQLite with EF Core, xUnit and FluentAssertions.
- Database: SQLite has a single writer and limited schema changes; it suits the demo and small deployments, and a move to a server database needs its own decision record.
- Time: the training programme is 8 weekly sessions of 2 hours; Release 1 must fit Weeks 2 to 7, with the capstone in Week 8.
- Governance: no deployment, push to remote, or schema migration happens without explicit human approval.

### Dependencies

| Dependency | Needed for | Status |
| --- | --- | --- |
| Claude Code and Claude API access for trainers and participants | Building with the AI team; transaction classification and the summary (BR-03, BR-05, BR-15 to BR-18) | Licensing and access to be confirmed |
| Synthetic sample statements for SBI, HDFC, ICICI, Axis and DBS (accounts and credit cards) | Parser building and accuracy testing (NFR-06) | To be prepared |
| Approved version of the training programme proposal | Aligning scope and calendar | Under stakeholder review |
| GitHub repository and CI | Review, pull requests, workflows | To be set up |
| Privacy and disclaimer check | Section 9 items before any public launch | Not started |


### AI model options

Claude can do both AI jobs in this product. It reads statement narrations and returns a structured result (transaction type, counterparty, category, confidence), and it writes the summary from figures the app has already calculated. Text extraction from the files and all arithmetic stay in ordinary code; the model never does the sums. The options below were considered, and the approved approach follows them. Check the provider's current model list before the build.

| Option | Best for | Points to weigh |
| --- | --- | --- |
| Claude, small fast tier (Haiku class) | Classifying large numbers of transactions | Lowest cost and fastest; use for the bulk of narrations that rules cannot settle |
| Claude, balanced tier (Sonnet class) | Hard-to-classify narrations and the written summary | Better judgement and writing; suggested default for the summary |
| Claude, top tier (Opus class) | Sparingly, for evaluation and difficult cases | Highest quality and cost; not needed for routine runs |
| Azure OpenAI (GPT family) | A second provider for comparison in the training weeks | Shows model switching behind one interface; separate access and approvals |
| Open-source model run locally (for example Llama or Mistral) | Keeping all text inside the organisation | No data leaves the machine; needs hardware and usually lower accuracy on Indian narrations |


Approved approach: rules first (clear UPI, ATM, charges and salary patterns), a small fast model for the rest, a balanced model for the summary, all behind one interface so the model can be swapped. Approved tiers: the small fast tier for bulk classification and the balanced tier for the summary. Hosting: the provider's own API is sufficient while the app uses synthetic data; a regional cloud route can be chosen by ADR if real data is ever used.

## 11. Risks and mitigations

The two highest risks are scope against a 16-hour training calendar and statement data that is messy or classified wrongly. Likelihood (L) and impact (I) are rated High, Medium or Low by the author and need owner review.

| ID | Risk | L | I | Mitigation | Owner (role) |
| --- | --- | --- | --- | --- | --- |
| R-01 | Scope cannot be built within 8 sessions of 2 hours | High | High | Release 1 demo slice only; other features become capstone backlog | Product owner |
| R-02 | Statement layouts vary widely and PDF extraction fails or misreads columns | High | High | Start with CSV and Excel, then text PDF; test on a layout library; reject unreadable files cleanly | Engineering lead |
| R-03 | Classification is wrong or overconfident, distorting totals and the summary | Medium | High | Confidence scores, review queue, correction learning, labelled test set re-run on every change | Engineering lead |
| R-04 | Summary sounds authoritative but is ungrounded, or reads as regulated advice | Medium | High | Every statement cites the family's figures; fixed disclaimer; no named products; evaluation set | Engineering lead |
| R-05 | Privacy or consent failure, especially for children's and seniors' data and statement contents | Medium | High | Consent records, role-scoped views, masking before AI use, legal review, synthetic data in training | Privacy and disclaimer check |
| R-06 | Missing or overlapping statements give wrong income and expense, or double counting | High | Medium | Duplicate detection, transfer netting, data-coverage notice showing months with no statement | Product owner |
| R-07 | Developers accept AI output without real review | High | Medium | Written human checkpoints, reviewer agent plus human review, justify-every-merge rule | Trainer |
| R-08 | Tool licensing or access not confirmed before Week 1 | Medium | High | Confirm accounts and API keys in the pre-flight checklist | L&D |
| R-09 | Hard-coded secrets or accidental migrations and deployments | Medium | High | Guard hooks, permission deny rules, secret scanning, no push or deploy by the AI | Engineering lead |
| R-10 | Members find uploading statements tedious and drop off | Medium | Medium | Clear instructions per bank, bulk upload, show value after the first statement | UX lead |
| R-11 | SQLite limits (single writer, schema changes) block scale | Low | Medium | Short transactions, keyset pagination; decision record before moving | Architect |
| R-12 | Model names and tool behaviour change between sessions | Medium | Low | Verify model identifier and tool version before each delivery; keep model in configuration | Trainer |


## 12. Delivery approach and milestones

Release 1 is built in five phases across the training weeks, with three human gates. Release 2 adds the holdings wizard, dashboards and summary; Release 3 adds the supporting features. Dates for Releases 2 and 3 still need the business owner.

| Phase | When | What lands | Gate after it |
| --- | --- | --- | --- |
| Prepare | Before Week 1 | Starter kit, sample statements, rehearsed labs | Labs rehearsed |
| Core | Weeks 2 to 3 | Skeleton, login, family and roles, statement upload | Build and tests green |
| Statements | Weeks 3 to 5 | Transaction type and category, timeline, family totals | None |
| Insight | Weeks 6 to 7 | Holdings wizard, dashboards, AI summary | Accuracy set passes (NFR-06) |
| Capstone | Week 8 | Each team ships one backlog feature | None |

Statement upload and classification is the foundation and the longest build; everything else reads its data. Gates fall after preparation, after the core slice, and after the classification accuracy set passes (NFR-06).

### How the AI-first model applies to every feature

Each feature follows the same loop. The AI executes; a named human decides at each step, and the checkpoints are written in the project plan before work starts.

1. The AI Analyst breaks the requirement into sized tasks and open questions; the human validates scope and priority.
2. The AI Architect proposes three distinct design options; the human decides and an ADR records it.
3. The AI Developer builds one vertical slice; the human reviews and approves or redirects.
4. The AI Reviewer and AI Tester check the slice; the human spot-checks coverage against the quality threshold.
5. The AI Debugger investigates failures with ranked hypotheses; the human validates the fix.
6. The AI DevOps engineer prepares the pipeline and release notes; the human approves and triggers any deployment.

## 13. Decisions, open questions, glossary and sign-off

### Decisions recorded

| Question | Decision |
| --- | --- |
| Who is the business owner and who approves each release? | Kalpita Technologies is the business owner |
| Is KinAikya a launch product or a training app? | Training reference app only; synthetic data; section 9 items are not launch gates |
| Which banks and cards come first? | SBI, HDFC, ICICI, Axis and DBS, for accounts and credit cards |
| Scanned or image PDFs? | Not supported |
| How long are uploaded files kept, and can members delete them? | Kept for 2 months, then removed automatically; members cannot delete files |
| Do transactions stay after their source file is removed? | Yes; they stay, and members cannot delete them |
| Revenue model? | Free for now |
| Who prepares the synthetic sample statements for the five issuers? | Claude, the AI assistant on this project, with the trainer checking realism |
| Which AI model? | Approved: rules first, Claude small fast tier for bulk classification, balanced tier for the summary, through the provider's own API (section 10) |
| Is the architecture CQRS or mediator-based? | No. Vertical slices with one use-case service per feature, called directly by thin endpoints; validation through endpoint filters; recorded in ADR 0007 (section 14) |
| Do the proposed rules of thumb apply? | Accepted by Kalpita Technologies (section 7) |
| Who does the privacy and disclaimer check? | The trainer, once before the app is demonstrated: section 9 items and the wording of the summary disclaimer |


### Open questions

None at present.

### Glossary

| Term | Meaning |
| --- | --- |
| UPI | Unified Payments Interface, India's instant payment system |
| VPA | Virtual Payment Address, the payee identifier such as name@bank |
| NEFT / IMPS / RTGS | Bank-to-bank transfer systems, shown here as net banking transfers |
| POS | Point of sale: a card payment at a shop terminal |
| Narration | The text a bank prints beside each transaction on a statement |
| Internal transfer | Money moved between two accounts of the same family; excluded from income and expense |
| Account Aggregator | RBI-regulated, consent-based way to share financial data between institutions |
| Paise | One hundredth of a rupee; amounts are stored as whole paise |
| Lakh / crore | 1,00,000 and 1,00,00,000; the Indian digit-grouping used to display money |
| Term insurance | Pure life cover that pays a sum on death within the term |
| Family floater | A health policy covering several family members under one sum insured |
| Financial year | April to March in India |
| HITL | Human in the loop: a person reviews or approves AI output at defined checkpoints |
| ADR | Architecture Decision Record, a short dated note of a decision and its alternatives |
| PWA | Progressive Web App, installable and partly usable offline |
| MoSCoW | Must, Should, Could, Won't prioritisation |


### Approval

| Role | Name | Decision | Date |
| --- | --- | --- | --- |
| Business owner |  |  |  |
| Engineering lead |  |  |  |
| L&D / training lead |  |  |  |
| Privacy and disclaimer check |  |  |  |

## 14. Solution architecture

KinAikya uses Clean Architecture with vertical slices. Each feature has one use-case service (for example StatementService) behind an interface, with a request record, a result DTO and a FluentValidation validator. Thin endpoints call the service directly; there is no CQRS and no mediator (ADR 0007). Cross-cutting concerns sit in endpoint filters and middleware: validation, JWT role policies, Serilog request logging and a global ProblemDetails handler.

Statement parsing, the AI model and the clock are reached only through ports (IStatementParser, IAiClient, IClock), so each can be replaced or faked in tests. Text sent to a model is masked first, and the model never does the sums (NFR-05, section 10).

### 14.1 Architecture at a glance

![Architecture at a glance](KinAikya_architecture_colour.png)

The numbered badges follow one request: (1) a family member signs in and opens a page; (2) the Angular app calls an endpoint; (3) filters validate the request and the endpoint calls one service; (4) the service uses a port; (5) an adapter reads a file, writes to SQLite or calls out; (6) only masked text goes to the model, and the figures stay in code.

### 14.2 The same architecture as swimlanes

![Architecture swimlanes](KinAikya_architecture_line-icons.png)

Each layer calls only the layer below it. The domain and rules depend on nothing above them, which keeps the classification rules and gap checks testable without a database or a model.

### 14.3 Architecture decision records

One short file per decision, written by the documenter after the human decides. The starter kit's `docs/adr/README.md` holds the same list.

| No. | Decision | Status | When |
| --- | --- | --- | --- |
| 0001 | Timestamp storage format in SQLite (UTC ticks vs ISO-8601 text) | Planned | Week 4, optional |
| 0002 | Statement parsing strategy: parser per issuer behind `IStatementParser` vs a generic column mapper; PDF text extraction library | Planned | Week 4, optional (decided in Week 2) |
| 0003 | Classification approach: rules first with AI fallback vs AI for every line; confidence threshold | Planned | Week 4, main exercise |
| 0004 | Duplicate and internal-transfer detection keys | Planned | Week 4, optional (decided in Week 2) |
| 0005 | Dashboards: pre-computed monthly totals vs on-demand aggregation | Planned | Release 2 |
| 0006 | AI client design and model tiers (small fast for classification, balanced for summary) | Planned | Weeks 6 to 7 |
| 0007 | No CQRS: use-case services per vertical slice | Accepted, 22 Nov 2026 | Before Week 1 |

### 14.4 Service responsibilities

| Service | Owns | Related requirements |
| --- | --- | --- |
| StatementService | Upload, parsing through IStatementParser, de-duplication, retention bookkeeping | BR-01 to BR-07 |
| TransactionService | Type and category assignment, rules first with a masked AI fallback, review queue, corrections | BR-03 to BR-06 |
| TimelineService | Timeline, search and filters, paging | BR-11 |
| WizardService | Holdings selection, question sets, answers per member and family | BR-08 to BR-10 |
| InsightService | Comparison, dashboards, facts block and the generated summary | BR-12 to BR-18 |

A service is split once it grows past about eight methods. A repository is added only where it earns its place; otherwise services use the database context directly.
