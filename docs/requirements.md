# PayLink — Phase 1 Requirements Pack

> **Project:** PayLink Digital Wallet & Utility Bill-Payment Backend  
> **Phase:** Phase 1 — Requirements, Design & DevOps Foundation (Due: Wednesday, 25 November 2026)  
> **Author:** Member 1 (Mohab Naser) — Requirements Lead  
> **Document Path:** `docs/requirements.md` (PDF submission: `docs/Phase1_Requirements_Pack.pdf`)

---

## 1. Document Control & Phase 1 Scope

### 1.1 Document Metadata

| Field | Value |
|---|---|
| **Project Name** | PayLink — Digital Wallet & Utility Bill-Payment Backend |
| **Document Title** | Phase 1 Requirements Pack |
| **Version & Status** | v1.2 — Final Phase 1 Submission (Git Tag: phase-1) |
| **Date** | 2026-11-24 |
| **Lead Author** | Member 1 (Mohab Naser) — Requirements Lead |
| **Course Deliverable** | Phase 1 Requirements Pack (10 / 30 Phase 1 points; 100-point project) |

### 1.2 Team Role Assignment (Team of 4)

Per Section 7 of the Student Brief, leadership roles rotate between Phase 1 and Phase 2. Phase 1 responsibilities are assigned as follows:

| Team Member | Phase 1 Role | Primary Deliverables |
|---|---|---|
| **Member 1 (Mohab Naser)** | Requirements & Product Lead | Requirements Pack (`docs/requirements.md` + PDF), Requirements prompt log |
| **Member 2 (Zeyad Abdel-Monem)** | Design & Architecture Lead | Design Pack (`docs/design/`): Use Case, Domain Class, Component, Sequence, State, ER diagrams; ADRs (`docs/adr/`) |
| **Member 3 (Youssef)** | DevOps & Backend Skeleton Lead | Protected `main` branch, `.NET 10` + React + Microsoft SQL Server Docker/Compose skeleton, GitHub Actions CI |
| **Member 4 (Sayed)** | Integration, QA & Prompt Log Lead | Hard-case & NFR test plan alignment, consolidated Prompt Log (`docs/prompt-log.md`) |

### 1.3 Declared Technology Stack (Fixed After Phase 1)

In accordance with Section 3.4 of the Student Brief and accepted repository ADRs (`docs/adr/ADR-001`–`ADR-003`), the team locks the following stack in Phase 1 (fixed for Phase 2):

| Layer | Declared Choice | Engineering Notes |
|---|---|---|
| **Backend API & Domain** | `.NET 10 (ASP.NET Core 10)` (`net10.0`, C#) | Modular Monolith + Clean Architecture (`PayLink.Api` host + 8 isolated modules + `BuildingBlocks` + `mock-billers/{AquaCo,ElectroCo,TopUpNet}`, per `ADR-002` & `ADR-003`); native `decimal` precision; OpenAPI (>=20 REST endpoints); evolves Notifications & Reconciliation to event-driven messaging in Phase 2 |
| **Web Client (UI)** | `React` (`src/Frontend/`) | Lightweight thin web client covering customer, agent, support, and admin workflows (grading focuses on the backend) |
| **Relational Database** | `Microsoft SQL Server` *(Locked per `ADR-001`)* | `EF Core SQL Server` provider; >=10 normalized tables, `decimal(18,2)` money columns, UTC `datetime2` timestamps, ACID transactions & explicit concurrency control, and versioned migrations committed to Git |
| **Containerization & CI** | Docker, Docker Compose, GitHub Actions | In Phase 1, `docker compose up` boots the `PayLink.Api` skeleton, React/Nginx frontend, and Microsoft SQL Server (with persistent `sqlserver_data` volume, per `docs/phase-1.md`), while the mock billers (`AquaCo`, `ElectroCo`, `TopUpNet`) are scaffolded under `mock-billers/` and wired into Compose in Phase 2; GitHub Actions CI builds, lints, runs tests (`UnitTests`, `IntegrationTests`, `ArchitectureTests`), and reports coverage (`>=70%` domain target in Phase 2) |

### 1.4 Module & Biller Scope

- **Modules (All 8 Included):** The system specifies all **6 core modules** (*Accounts and Wallet*, *Biller Catalog*, *Payment Processing*, *Biller Integration*, *Fees and Commissions*, *Notifications*) plus both **extra modules** (*Fraud Checks*, *Reconciliation*) to satisfy all Must and Should requirements and support Phase 2 event-driven architecture evolution.
- **Billers:** The **3 live billers** (*ElectroCo*, *AquaCo*, *TopUpNet*) are **Must** scope per `FR-15`. **NetCo** (daily batch CSV internet billing) is documented as **Optional / Could** per `FR-15`, while its tiered internet fee schedule (`2.00 EGP` up to `200.00 EGP`, `4.00 EGP` above `200.00 EGP`) is retained in fee configuration so a batch adapter can be enabled without modifying core modules.

---

## 2. Problem Summary

### 2.1 Business Context & Financial Correctness Stakes

PayLink is an Egyptian digital wallet and utility bill-payment platform serving two channels: direct self-service users paying bills through a mobile or web application, and walk-in cash customers served by retail shop **agents** operating PayLink terminals. PayLink earns revenue through configurable service fees on each completed payment and shares a percentage of that fee as commission with retail agents.

Because PayLink custodies user funds in EGP wallets and routes real financial obligations to external utility companies, engineering errors carry direct monetary, legal, and reputational consequences. Double-charging a wallet on a network retry, allowing concurrent requests to push a wallet balance below zero, losing track of funds during a biller timeout, or refunding a payment that the biller actually settled would immediately erode customer trust and expose the company to financial losses and regulatory scrutiny. PayLink therefore requires a backend designed from the ground up for **exact financial correctness**, **biller protocol extensibility**, and **high throughput during peak monthly billing spikes**.

### 2.2 Ledger-Derived Wallet Model

Every customer and agent wallet holds Egyptian Pounds (`EGP`) split into two distinct logical balances:

- **Available Balance:** Cleared funds immediately usable for new bill payments.
- **Held Balance:** Funds provisionally reserved for in-flight payments awaiting definitive confirmation or refusal from an external biller.

PayLink strictly prohibits overwriting balance columns directly. Every money movement—top-up, hold reservation, final settlement debit, fee revenue credit, agent commission credit, hold release, or approved compensating refund—is recorded as an immutable **ledger entry** using exact decimal arithmetic. A wallet's available and held balances are always deterministically derived from the sum of its ledger entries, ensuring full auditability and reconciliation integrity.

### 2.3 End-to-End Payment Flow (9 Steps)

A typical utility payment progresses through nine tightly coordinated stages:

1. **Authentication & Tier Lookup:** Identify the payer (Customer or Agent), verify active account status, and load the verification tier (Basic or Verified) governing daily limits.
2. **Bill Inquiry:** For live billers supporting inquiry, query the biller with required service identifiers (such as meter or account number) and retrieve the current bill amount due.
3. **Fee & Total Calculation:** Compute the applicable service fee (fixed, percentage with minimum, tiered, or active zero-fee promotion) and present the itemized bill amount, service fee, and total payable amount prior to confirmation.
4. **Fraud & Limit Validation:** Execute a configurable chain of pre-payment checks verifying account block status, single-payment bounds, daily cumulative limit (evaluated on bill amount only), and short-window transaction velocity.
5. **Atomic Funds Hold:** Reserve the total payable amount (`bill amount + service fee`) by recording ledger entries moving funds from the payer's available balance to held balance before contacting any external biller.
6. **External Biller Dispatch:** Transmit the payment request through the biller's protocol adapter using a unique PayLink payment reference and idempotent client request protection.
7. **Confirmation & Settlement Accounting:** Once the biller confirms payment, finalize the hold into a settled debit, credit PayLink's fee revenue ledger, and—for agent-initiated payments—credit the agent's 40% commission ledger entry.
8. **Asynchronous Receipt Delivery:** Dispatch SMS and push notifications (confirmation receipt or clear failure reason) asynchronously so messaging provider failures never block or roll back payment finality.
9. **Nightly Reconciliation:** Ingest each biller's daily settlement file, match external records against PayLink's internal payment and ledger records, and flag any status or amount discrepancies for Support investigation.

Every stage in this pipeline can fail—slow networks trigger duplicate app submissions, billers time out or reject requests, concurrent requests race for the same wallet balance, callbacks arrive twice, and SMS gateways go offline. PayLink's requirements focus explicitly on deterministic, zero-loss handling of each failure mode.

### 2.4 External Billers & Phase 2 Extensibility Requirement

PayLink integrates with four heterogeneous utility billers (implemented via controllable mock servers during development and testing):

| Biller | Utility Service | Protocol & Format | Operational Behaviour | Scope |
|---|---|---|---|---|
| **ElectroCo** | Electricity bills | REST / JSON (sync) | Fast (<1 s); inquiry by meter number; immediate confirmation | **Must** |
| **AquaCo** | Water bills | SOAP-style XML over HTTP | Slower (2–4 s); distinct fields/error codes; rejects overpayment above bill amount | **Must** |
| **TopUpNet** | Mobile top-up | REST / JSON (async) | Returns `"accepted"` immediately; posts `"success"` or `"failed"` to callback URL minutes later | **Must** |
| **NetCo** | Internet bills | Daily batch CSV file | No live inquiry; daily batch upload; result CSV received next morning | **Optional (Could)** |

> **Phase 2 Change-Request Constraint (ElectroCo API v2):** In Phase 2, ElectroCo migrates to a new API version that renames JSON fields, shifts amounts from EGP pounds to piasters, and mandates cryptographic request signing. PayLink's architecture must isolate biller protocols behind adapters so that absorbing ElectroCo v2—or onboarding an entirely new biller—requires changes **only** inside the *Biller Integration* module and configuration, leaving all other modules untouched.

### 2.5 System Modules Overview (8 Modules)

Each module exposes a clear public interface, owns its internal logic, and carries dedicated automated tests:

| # | Module | Category | Core Responsibility |
|---|---|---|---|
| 1 | **Accounts and Wallet** | Core | Customers, agents, KYC verification levels, EGP wallets, append-only ledger entries, holds, top-ups, and refunds |
| 2 | **Biller Catalog** | Core | Biller and service registry, required input field schemas (meter/phone/account), min/max bounds, active/disabled flags |
| 3 | **Payment Processing** | Core | Strict 8-state payment lifecycle, idempotency enforcement, orchestration of the 9-step payment workflow, Support lookup |
| 4 | **Biller Integration** | Core | Protocol-hiding adapter per biller (REST, SOAP/XML, async callback, optional batch), 10 s timeout, retry scheduler, callback handler |
| 5 | **Fees and Commissions** | Core | Configurable fee calculation (fixed, percentage with minimum, tiered, promotion override) and 40% agent commission accounting |
| 6 | **Notifications** | Core | Asynchronous SMS, push, and email dispatch, configurable templates, 3-attempt retry policy, undelivered tracking |
| 7 | **Fraud Checks** | Extra | Chain of pre-payment rules: blocked-account check, single-payment bounds, daily cumulative limit, and 60-second velocity rule |
| 8 | **Reconciliation** | Extra | Nightly settlement file ingestion, automated matching against PayLink records, discrepancy reporting, and `Unknown` resolution |

---

## 3. Stakeholders

### 3.1 Primary Stakeholders (Direct System Users)

| Stakeholder | Description & Role | Primary Goals & Needs | Modules Touched |
|---|---|---|---|
| **Customer (Basic Tier)** | Newly registered individual user with standard verification (`5,000 EGP/day` limit) | Top up wallet easily; see accurate bill amounts and fees upfront; pay bills quickly with zero double-charging; view available/held balances and history; receive instant receipts or clear failure reasons | Accounts & Wallet, Biller Catalog, Payment Processing, Fees & Commissions, Fraud Checks, Notifications |
| **Customer (Verified Tier)** | KYC-upgraded individual user with elevated daily limit (`30,000 EGP/day`) | Same core capabilities as Basic Customer, plus higher daily bill-payment throughput for large or multiple monthly utility bills | Accounts & Wallet, Biller Catalog, Payment Processing, Fees & Commissions, Fraud Checks, Notifications |
| **Retail Agent** | Shop owner operating a PayLink terminal for walk-in cash customers | Pay bills reliably from the Agent's own wallet on behalf of cash customers; facilitate customer cash top-ups; earn accurate 40% service-fee commissions upon payment completion; track balances and commission ledger | Accounts & Wallet, Biller Catalog, Payment Processing, Fees & Commissions, Fraud Checks, Notifications |
| **System Administrator (Admin)** | Internal PayLink operations & product manager | Onboard, edit, or disable billers and services; update fee schedules, promotion windows, and fraud/limit thresholds without redeploying; review daily payment, fee, commission, and failure totals | Biller Catalog, Fees & Commissions, Fraud Checks, Accounts & Wallet, Reconciliation |
| **Support Employee** | Customer service & operations specialist handling disputes and exceptions | Search any payment by reference and inspect its full state/ledger/notification history; block or unblock suspicious/compromised accounts; investigate nightly reconciliation discrepancies; approve or reject refund requests on completed payments | Payment Processing, Accounts & Wallet, Fraud Checks, Reconciliation, Notifications |

### 3.2 Secondary & External Stakeholders

| Stakeholder | Description & Role | Primary Goals & Needs | Modules Touched |
|---|---|---|---|
| **External Billers** (*ElectroCo, AquaCo, TopUpNet, NetCo*) | Utility companies receiving bill payments and publishing settlement files | Strict compliance with each biller's API/XML/CSV contract; unique references; zero duplicate bill settlements; prompt resolution of nightly reconciliation mismatches | Biller Integration, Reconciliation |
| **Notification Providers** (*SMS, Push, Email Gateways*) | Third-party communication channels delivering customer alerts | Resilient asynchronous delivery with bounded retries so transient gateway outages do not amplify load or break payment flows | Notifications |
| **PayLink Management & Regulators / Compliance** | Executive leadership, finance auditors, and Egyptian fintech compliance bodies | Zero financial leakage (no negative balances or double charges); 100% immutable audit trail (who, when, why) for every money movement and admin action; rapid biller onboarding and peak-day scalability | All 8 Modules |

---

## 4. Domain Rules, Payment Lifecycle & Hard Cases Reference

### 4.1 Payment State Machine (Exact Section 2.5 Specification)

Every payment exists in **exactly one** of **8 states**: `Initiated`, `FundsHeld`, `Rejected`, `SentToBiller`, `Completed`, `Failed`, `Unknown`, and `Refunded`. Only the **9 transitions** listed below are legal; any other transition must be rejected by the domain state machine.

| # | From State | Triggering Event | To State | Financial & System Effect |
|---|---|---|---|---|
| 1 | `Initiated` | Fraud checks pass and wallet has sufficient available funds | `FundsHeld` | Append hold ledger entries moving `bill_amount + service_fee` from available to held |
| 2 | `Initiated` | Fraud check fails or available funds are insufficient | `Rejected` | No funds held; clear rejection reason returned to caller |
| 3 | `FundsHeld` | Payment request dispatched to biller adapter | `SentToBiller` | External call initiated with unique PayLink payment reference |
| 4 | `SentToBiller` | Biller confirms payment | `Completed` | Finalize hold to settled debit; credit fee revenue; credit 40% agent commission (if agent); emit receipt notification |
| 5 | `SentToBiller` | Biller refuses payment | `Failed` | Record biller refusal code/reason; trigger immediate hold release |
| 6 | `SentToBiller` | No definitive answer within 10 s live-biller timeout | `Unknown` | Keep funds held; inform payer payment is processing; schedule retries (1, 5, 15 min) |
| 7 | `Unknown` | Biller later confirms (via callback, retry query, or settlement file) | `Completed` | Finalize hold to settled debit; credit fee revenue and agent commission (if agent); emit receipt notification |
| 8 | `Unknown` | Biller later refuses, or nightly reconciliation confirms no payment | `Failed` | Record confirmed non-receipt; trigger hold release |
| 9 | `Failed` | Held funds released back to payer's wallet | `Refunded` | Append release ledger entries moving `bill_amount + service_fee` from held to available; emit failure/refund notification |

**Strict Lifecycle Invariants:**

- **Final (Terminal) States:** `Completed`, `Rejected`, and `Refunded` are strictly terminal. No transitions may originate from them.
- **No Auto-Refund from `Unknown`:** A payment in `Unknown` is **never** refunded automatically. Funds remain held until definitive confirmation (retry response, async callback, or nightly reconciliation) establishes that the biller did not receive the payment (`Unknown -> Failed -> Refunded`).
- **Closed Transition Set:** No shortcuts (such as `Initiated -> Completed`, `FundsHeld -> Completed`, `Unknown -> Refunded`, or `Completed -> Refunded`) are allowed.
- **Async Biller Acknowledgement (TopUpNet):** TopUpNet's initial `"accepted"` HTTP response is recorded as metadata while the payment stays in `SentToBiller` (or transitions to `Unknown` once the 10-second timeout elapses), preserving the exact 8-state machine without inventing extra states.
- **Post-Completion Refunds (`FR-27`):** Because `Completed` is terminal, an approved refund of a `Completed` payment is modeled as a separate `RefundRequest` workflow with compensating ledger entries rather than mutating the original payment's state.

### 4.2 Fixed Business Rules (Exact Section 2.6 Specification)

All business rules below are fixed for PayLink's problem specification and **must be stored in runtime configuration (never hardcoded in source code)** so Admins can maintain them per `FR-24`:

| # | Rule Name | Fixed Configured Value | Scope & Application Notes |
|---|---|---|---|
| 1 | **Daily payment limit** | `5,000.00 EGP` (Basic) / `30,000.00 EGP` (Verified) | Applies strictly to **bill amount only** (service fee excluded); calendar day in `Africa/Cairo` (UTC+2) |
| 2 | **Single-payment min & max** | `5.00 EGP` min / `10,000.00 EGP` max | Applies strictly to **bill amount only** (service fee excluded); biller catalog may set tighter bounds |
| 3 | **Fee — Electricity & Water** | Fixed `2.50 EGP` | Applies to ElectroCo and AquaCo payments |
| 4 | **Fee — Mobile top-up** | `1.5%` of bill amount, minimum `1.00 EGP` | Applies to TopUpNet; exact decimal rounded to 2 decimal places (`AwayFromZero`) |
| 5 | **Fee — Internet** | Tiered: `2.00 EGP` if `<= 200.00 EGP`; `4.00 EGP` if `> 200.00 EGP` | Configured for NetCo (Optional/Could batch biller) and any future internet biller |
| 6 | **Promotion** | `0.00 EGP` service fee for **one chosen biller** | Active only within configurable start and end timestamps; overrides standard fee for that biller |
| 7 | **Agent commission** | `40%` of the service fee | Credited to the **Agent's wallet** via ledger entry **only when** payment reaches `Completed` |
| 8 | **Velocity rule** | `> 5` payment attempts in `60 seconds` -> `10-minute` block | Rolling 60-second window per account; 6th attempt is rejected and triggers automatic 10-minute block |
| 9 | **Biller timeout** | `10 seconds` for live billers | Applies to ElectroCo, AquaCo, and TopUpNet; timeout moves `SentToBiller -> Unknown` |
| 10 | **Unknown payment retries** | Up to `3` status re-queries at `1`, `5`, and `15 minutes` | Executed after entering `Unknown`; if still unresolved after 3rd retry, waits for nightly reconciliation |
| 11 | **Notification retry** | `3` retries, then marked `Undelivered` | Applies to failed SMS, email, and push deliveries; never blocks or reverts payment completion |
| 12 | **Rounding & money types** | Exact `decimal` types only (never `float` / `double`) | C# `decimal` + Microsoft SQL Server `decimal(18,2)`; `MidpointRounding.AwayFromZero` to nearest `0.01 EGP` |

### 4.3 Hard Cases Traceability Matrix (Exact Section 2.7 Specification)

Every Hard Case below maps directly to Functional Requirements, Non-Functional Requirements, and at least one mandatory automated test in Phase 2:

| ID | Hard Case Situation (Section 2.7) | Required System Outcome | Mapped FRs | Mapped NFRs |
|---|---|---|---|---|
| **HC-1** | Mobile app sends the same payment twice due to slow network | One payment, one charge; second request returns the first result | `FR-9`, `FR-10`, `FR-5`, `FR-12` | `NFR-1`, `NFR-5` |
| **HC-2** | ElectroCo takes 12 seconds to answer (>10 s timeout) | Payment becomes `Unknown`; customer told it is being processed; money stays held | `FR-13`, `FR-11`, `FR-12`, `FR-15` | `NFR-1`, `NFR-3` |
| **HC-3** | AquaCo refuses with an error code | Payment becomes `Failed`; hold released (`Refunded`); customer receives SMS with clear reason | `FR-11`, `FR-12`, `FR-15`, `FR-22` | `NFR-1`, `NFR-5` |
| **HC-4** | Two payments from same wallet arrive simultaneously; balance covers only one | Exactly one succeeds; the other is `Rejected`; balance never goes negative | `FR-5`, `FR-9`, `FR-11`, `FR-12` | `NFR-1`, `NFR-7` |
| **HC-5** | SMS provider is down when a payment completes | Payment still transitions to `Completed`; SMS retried 3 times then marked `Undelivered` | `FR-22`, `FR-23`, `FR-11` | `NFR-3`, `NFR-5` |
| **HC-6** | TopUpNet calls the callback URL twice with `"success"` | Payment completes once (single settlement & commission); duplicate callback ignored and logged | `FR-14`, `FR-11`, `FR-5`, `FR-25` | `NFR-1`, `NFR-5` |
| **HC-7** | Nightly settlement file lists a payment PayLink recorded as `Failed` | Discrepancy flagged in daily reconciliation report for Support review | `FR-26`, `FR-20`, `FR-25` | `NFR-1`, `NFR-5` |
| **HC-8** | A new biller must be added | Only a new integration adapter and configuration are added; existing modules remain unchanged | `FR-6`, `FR-15`, `FR-24` | `NFR-4`, `NFR-6` |

---

## 5. Functional Requirements (All 28 User Stories: `FR-1` – `FR-28`)

### 5.1 MoSCoW Priority Summary & Master Index

All 28 functional requirements from Section 3.2 of the Student Brief are preserved with their exact IDs and exact MoSCoW priorities (**19 Must**, **7 Should**, **2 Could** — zero Must requirements dropped or downgraded).

| Priority | Count | Story IDs |
|---|---|---|
| **Must** | 19 | `FR-1`, `FR-3`, `FR-4`, `FR-5`, `FR-6`, `FR-7`, `FR-8`, `FR-9`, `FR-10`, `FR-11`, `FR-12`, `FR-13`, `FR-14`, `FR-15`, `FR-16`, `FR-18`, `FR-20`, `FR-22`, `FR-25` |
| **Should** | 7 | `FR-2`, `FR-17`, `FR-19`, `FR-21`, `FR-23`, `FR-24`, `FR-26` |
| **Could** | 2 | `FR-27`, `FR-28` |
| **Total** | **28** | `FR-1` through `FR-28` |

| ID | Summary Title | Module | Priority | Hard Cases |
|---|---|---|---|---|
| `FR-1` | Customer registration with Basic verification | Accounts and Wallet | **Must** | — |
| `FR-2` | Customer upgrade to Verified tier | Accounts and Wallet | **Should** | — |
| `FR-3` | View wallet available/held balance & transaction history | Accounts and Wallet | **Must** | — |
| `FR-4` | Wallet top-up via simulated card or agent cash | Accounts and Wallet | **Must** | — |
| `FR-5` | Ledger-driven balance changes & balance computation | Accounts and Wallet | **Must** | `HC-1`, `HC-4`, `HC-6` |
| `FR-6` | Admin adds, edits, and disables billers & services | Biller Catalog | **Must** | `HC-8` |
| `FR-7` | Customer views active billers & required input fields | Biller Catalog | **Must** | — |
| `FR-8` | Live bill inquiry with amount, fee, and total preview | Payment Processing | **Must** | — |
| `FR-9` | Customer pays a utility bill from wallet | Payment Processing | **Must** | `HC-1`, `HC-4` |
| `FR-10` | Idempotent payment handling for repeated requests | Payment Processing | **Must** | `HC-1` |
| `FR-11` | Strict enforcement of Section 2.5 payment lifecycle | Payment Processing | **Must** | `HC-2`, `HC-3`, `HC-4`, `HC-5`, `HC-6` |
| `FR-12` | Pre-biller funds hold and failure hold release | Payment Processing | **Must** | `HC-1`, `HC-2`, `HC-3`, `HC-4` |
| `FR-13` | Biller timeout to `Unknown` & 1/5/15-min retry schedule | Biller Integration | **Must** | `HC-2` |
| `FR-14` | Asynchronous TopUpNet callbacks & duplicate suppression | Biller Integration | **Must** | `HC-6` |
| `FR-15` | Multi-format biller adapters (3 live Must; NetCo Could) | Biller Integration | **Must** | `HC-2`, `HC-3`, `HC-8` |
| `FR-16` | Configurable fee calculation & single-biller promotion | Fees and Commissions | **Must** | — |
| `FR-17` | Agent bill payment from agent wallet & 40% commission | Fees and Commissions | **Should** | — |
| `FR-18` | Single-payment and daily limit enforcement (bill amount) | Fraud Checks | **Must** | — |
| `FR-19` | Velocity rule (>5 payments in 60 s -> 10-min block) | Fraud Checks | **Should** | — |
| `FR-20` | Support payment search by reference & full history | Payment Processing | **Must** | `HC-7` |
| `FR-21` | Support manual account block and unblock | Fraud Checks | **Should** | — |
| `FR-22` | SMS and push notifications on completion and failure | Notifications | **Must** | `HC-3`, `HC-5` |
| `FR-23` | Notification retry (3 attempts) then mark undelivered | Notifications | **Should** | `HC-5` |
| `FR-24` | Admin updates fee and limit configuration without redeploy | Fees and Commissions | **Should** | `HC-8` |
| `FR-25` | Immutable audit log for all money & admin actions | Reconciliation & Audit | **Must** | `HC-6`, `HC-7` |
| `FR-26` | Daily reconciliation report from biller settlement file | Reconciliation & Audit | **Should** | `HC-7` |
| `FR-27` | Customer refund request on completed payment & approval | Payment Processing | **Could** | — |
| `FR-28` | Admin daily totals report (payments, fees, commissions, failures) | Reconciliation & Audit | **Could** | — |

---

### 5.2 Module 1 — Accounts and Wallet (`FR-1` – `FR-5`)

#### FR-1 — Customer Registration with Basic Verification
**Module:** Accounts and Wallet · **Priority:** Must · **Related Hard Cases:** —

> **As a** new customer, **I want** to register a PayLink account and automatically receive a Basic verification tier and EGP wallet, **so that** I can immediately top up funds and pay utility bills within Basic limits.

**Acceptance Criteria:**
1. **Given** an unregistered valid Egyptian mobile number, email address, full name, and strong password, **When** the customer submits a registration request, **Then** PayLink creates the account with role `Customer`, verification level `Basic` (`5,000.00 EGP` daily bill-amount limit), and an active EGP wallet with `0.00 EGP` available balance and `0.00 EGP` held balance, returning HTTP `201 Created`.
2. **Given** a mobile number or email address already associated with an existing PayLink account, **When** a registration request is submitted with that identifier, **Then** PayLink rejects the request with HTTP `409 Conflict` and creates no duplicate account or wallet.
3. **Given** a registration payload with a malformed phone number, missing required fields, or weak password, **When** the request is submitted, **Then** PayLink rejects it with HTTP `400 Bad Request` detailing the exact validation errors.

---

#### FR-2 — Upgrade Customer Account to Verified Tier
**Module:** Accounts and Wallet · **Priority:** Should · **Related Hard Cases:** —

> **As a** Basic-tier customer (via Admin/KYC verification), **I want** my account upgraded to the Verified verification level, **so that** my daily bill-payment limit increases from 5,000 EGP to 30,000 EGP.

**Acceptance Criteria:**
1. **Given** an active customer account currently at verification level `Basic`, **When** an authorized Admin/KYC operator approves the upgrade to `Verified`, **Then** the account's verification level updates to `Verified`, subsequent payment checks immediately apply the configured `30,000.00 EGP` daily bill-amount limit, and an audit log entry (`FR-25`) records who performed the upgrade and why.
2. **Given** a customer account that already spent `4,500.00 EGP` in bill amounts today while `Basic` and is upgraded to `Verified`, **When** the customer submits a `6,000.00 EGP` bill payment later the same day, **Then** the daily limit check evaluates `4,500.00 + 6,000.00 = 10,500.00 EGP <= 30,000.00 EGP` and allows the payment to proceed.
3. **Given** a non-Admin user (e.g., Customer) attempts to call the verification-upgrade endpoint, **When** the request is processed, **Then** PayLink denies it with HTTP `403 Forbidden`.

---

#### FR-3 — View Wallet Balances and Transaction History
**Module:** Accounts and Wallet · **Priority:** Must · **Related Hard Cases:** —

> **As a** customer or agent, **I want** to view my wallet's available balance, held balance, and chronological transaction history, **so that** I always know how much money is spendable, how much is reserved for pending bills, and why each balance changed.

**Acceptance Criteria:**
1. **Given** an authenticated customer whose wallet has `1,000.00 EGP` deposited and `352.50 EGP` currently held for an in-flight ElectroCo payment, **When** the customer requests their wallet summary, **Then** PayLink returns `availableBalance: 647.50`, `heldBalance: 352.50`, and `currency: "EGP"` derived directly from ledger entries.
2. **Given** an authenticated customer with 25 recorded ledger/payment events, **When** the customer requests paginated transaction history (`page=1, pageSize=10`), **Then** PayLink returns the 10 most recent entries in reverse chronological order including timestamp, entry type (top-up, hold, settlement, refund, commission), exact decimal amount, payment reference, and current payment status.
3. **Given** an authenticated customer attempting to query another user's wallet ID, **When** the request is received, **Then** PayLink returns HTTP `403 Forbidden` and exposes no balance or history data.

---

#### FR-4 — Wallet Top-Up (Simulated Card or Agent Cash)
**Module:** Accounts and Wallet · **Priority:** Must · **Related Hard Cases:** —

> **As a** customer, **I want** to top up my wallet using a simulated payment card or via cash handed to a retail agent, **so that** I have cleared EGP funds available to pay utility bills.

**Acceptance Criteria:**
1. **Given** an authenticated active customer with `availableBalance = 100.00 EGP`, **When** the customer completes a simulated card top-up of `500.00 EGP` with a valid `Idempotency-Key`, **Then** PayLink appends a `TOP_UP_CARD` credit ledger entry of `+500.00 EGP`, the computed `availableBalance` becomes `600.00 EGP`, and an audit log record is created.
2. **Given** an authenticated Retail Agent initiating a cash top-up of `250.00 EGP` for a registered customer account, **When** the top-up succeeds, **Then** PayLink appends a `TOP_UP_AGENT_CASH` credit ledger entry of `+250.00 EGP` to the customer's wallet referencing the Agent's ID and logs the action in the audit log.
3. **Given** a top-up request with an amount `<= 0.00 EGP`, more than 2 decimal places (e.g., `10.005`), or targeting a blocked/non-existent wallet, **When** submitted, **Then** PayLink rejects the request with HTTP `400 Bad Request` (or `404`/`422`) and creates zero ledger entries.

---

#### FR-5 — Ledger-Driven Balance Integrity & Concurrency Safety
**Module:** Accounts and Wallet · **Priority:** Must · **Related Hard Cases:** `HC-1`, `HC-4`, `HC-6`

> **As a** financial platform engineer, **I want** every balance change to be stored as an immutable append-only ledger entry and all wallet balances to be computed from those entries under transactional locking, **so that** balances are auditable and never become negative or inconsistent.

**Acceptance Criteria:**
1. **Given** any financial operation (top-up, funds hold, hold settlement, hold release, agent commission credit, or approved post-completion refund), **When** the operation executes, **Then** PayLink inserts immutable `ledger_entries` records using exact `decimal` (`decimal(18,2)`) without issuing direct overwrite updates to a mutable balance column, and the wallet's `availableBalance` and `heldBalance` equal the exact algebraic sum of their ledger entries.
2. **Given** a wallet with `availableBalance = 400.00 EGP` and two concurrent payment requests of `352.50 EGP` each arriving at the exact same instant (**HC-4**), **When** both requests attempt to place holds, **Then** database row-level locking serializes the wallet hold evaluation so that exactly one request transitions to `FundsHeld` (`availableBalance = 47.50 EGP`, `heldBalance = 352.50 EGP`), the second transitions `Initiated -> Rejected` (`INSUFFICIENT_FUNDS`), and `availableBalance` never drops below `0.00 EGP`.
3. **Given** any application code path or API endpoint, **When** attempting to modify or delete an existing `ledger_entries` row, **Then** no update/delete capability is exposed and all corrections occur exclusively via new compensating ledger entries.

---

### 5.3 Module 2 — Biller Catalog (`FR-6` – `FR-7`)

#### FR-6 — Admin Management of Billers and Services
**Module:** Biller Catalog · **Priority:** Must · **Related Hard Cases:** `HC-8`

> **As an** Admin, **I want** to add, edit, and disable billers and their utility services in the catalog, **so that** PayLink can onboard new billers via configuration or suspend unhealthy/retired billers without touching core modules.

**Acceptance Criteria:**
1. **Given** an authenticated Admin submitting a new biller definition (biller code, display name, category, adapter key, required input schema, min/max amounts, active status), **When** the request is validated and saved, **Then** the biller is persisted in the catalog, immediately discoverable when active, requires zero code changes outside `Biller Integration` (`HC-8`), and writes an audit log entry (`FR-25`).
2. **Given** an existing active biller (e.g., AquaCo), **When** an Admin edits its display metadata, required input field validation regex, or disables it (`isActive = false`), **Then** new bill inquiries and payment initiations against a disabled biller are rejected with `BILLER_DISABLED`, while historical payments and in-flight settlement/reconciliation continue undisturbed.
3. **Given** an Admin attempts to configure a biller's min amount lower than the global minimum (`5.00 EGP`) or greater than its max amount, **When** saving the biller, **Then** PayLink rejects the update with HTTP `400 Bad Request` explaining the invalid bounds.

---

#### FR-7 — Customer Discovery of Active Billers and Required Input Fields
**Module:** Biller Catalog · **Priority:** Must · **Related Hard Cases:** —

> **As a** customer or agent, **I want** to view the list of active billers, their services, and the exact input fields each requires, **so that** I know what identifier (such as meter number or phone number) to enter before paying.

**Acceptance Criteria:**
1. **Given** a catalog containing active billers (`ElectroCo`, `AquaCo`, `TopUpNet`) and one disabled biller (`LegacyTel`), **When** an authenticated customer or agent queries `GET /api/billers`, **Then** PayLink returns only active billers with their service types, required input field definitions (name, data type, regex/format hint, mandatory flag), inquiry-support flag, and effective min/max bill amounts; `LegacyTel` is excluded.
2. **Given** an authenticated customer querying the schema for `ElectroCo`, **When** the catalog responds, **Then** the response includes the mandatory `meterNumber` input field, category `Electricity`, and live inquiry capability `true`.
3. **Given** an authenticated customer querying the schema for `TopUpNet`, **When** the catalog responds, **Then** the response includes the mandatory `mobileNumber` field and allows user-specified top-up amounts within `[5.00, 10,000.00]` EGP.

---

### 5.4 Module 3 — Payment Processing & Support Operations (`FR-8` – `FR-12`, `FR-20`, `FR-27`)

#### FR-8 — Bill Inquiry with Amount, Fee, and Total Preview
**Module:** Payment Processing · **Priority:** Must · **Related Hard Cases:** —

> **As a** customer or agent, **I want** to run a bill inquiry and inspect the exact bill amount, service fee, and grand total before confirming payment, **so that** there are no surprise charges before my funds are held.

**Acceptance Criteria:**
1. **Given** an active `ElectroCo` biller (fee `2.50 EGP`, no active promotion) and a valid meter number whose mock biller reports `350.00 EGP` due, **When** the customer runs a bill inquiry, **Then** PayLink queries the ElectroCo adapter, computes the fee via `Fees and Commissions`, and returns `billAmount: 350.00`, `serviceFee: 2.50`, `totalAmount: 352.50`, and `currency: "EGP"` without placing any hold on the wallet.
2. **Given** an active `0.00 EGP` promotion configured on `ElectroCo`, **When** the customer runs the same bill inquiry for `350.00 EGP`, **Then** PayLink returns `billAmount: 350.00`, `serviceFee: 0.00`, `totalAmount: 350.00`, and `promotionApplied: true`.
3. **Given** an invalid or unknown meter number rejected by `AquaCo` (SOAP fault/error code), **When** the customer runs a bill inquiry, **Then** PayLink translates the biller XML error into a clear HTTP `404`/`422` response (`BILL_NOT_FOUND` or mapped biller error) and places no wallet hold.
4. **Given** a biller that does not require external bill lookup (such as `TopUpNet` where the user enters `100.00 EGP`), **When** the customer requests a fee preview, **Then** PayLink returns `billAmount: 100.00`, `serviceFee: 1.50`, and `totalAmount: 101.50` without making an unnecessary inquiry call.

---

#### FR-9 — Pay a Utility Bill from Wallet
**Module:** Payment Processing · **Priority:** Must · **Related Hard Cases:** `HC-1`, `HC-4`

> **As a** customer, **I want** to pay a utility bill from my PayLink wallet, **so that** my bill is settled immediately and accurately without visiting a utility office.

**Acceptance Criteria:**
1. **Given** an authenticated `Basic` customer with `availableBalance = 500.00 EGP`, an active `ElectroCo` bill of `350.00 EGP` (fee `2.50 EGP`, total `352.50 EGP`), and a unique `Idempotency-Key`, **When** the customer submits the payment and ElectroCo confirms within 1 second, **Then** the payment transitions `Initiated -> FundsHeld -> SentToBiller -> Completed`, `availableBalance` becomes `147.50 EGP`, `heldBalance` returns to `0.00 EGP`, PayLink's fee revenue ledger is credited `2.50 EGP`, and the API returns the unique payment reference and `Completed` status.
2. **Given** a customer with `availableBalance = 351.00 EGP` attempting to pay a `350.00 EGP` ElectroCo bill (requiring `352.50 EGP` including the `2.50 EGP` fee), **When** the payment is submitted, **Then** the payment transitions `Initiated -> Rejected` (`INSUFFICIENT_FUNDS`), zero funds are held, and the biller is never called.
3. **Given** an `AquaCo` water bill of `120.00 EGP`, **When** the customer submits a payment specifying `150.00 EGP` (exceeding the billed amount), **Then** PayLink rejects the overpayment (`OVERPAYMENT_NOT_ALLOWED`) or handles AquaCo's refusal by transitioning `SentToBiller -> Failed -> Refunded` with full hold release.
4. **Given** two simultaneous payment requests from the same wallet where available funds cover only one (**HC-4**), **When** processed concurrently, **Then** exactly one payment proceeds and the second is `Rejected` (`INSUFFICIENT_FUNDS`) with zero negative balance.

---

#### FR-10 — Idempotent Payment Request Processing
**Module:** Payment Processing · **Priority:** Must · **Related Hard Cases:** `HC-1`

> **As a** customer on an unreliable mobile network, **I want** repeated submissions of the same payment request carrying the same idempotency key to return the original result without charging me twice, **so that** network retries never cause duplicate bill payments.

**Acceptance Criteria:**
1. **Given** a customer submits a `350.00 EGP` ElectroCo payment with `Idempotency-Key: "pay-abc-123"` that succeeds (`Completed`, debit `352.50 EGP`), **When** the mobile app retries the identical request with `Idempotency-Key: "pay-abc-123"` (**HC-1**), **Then** PayLink creates no second payment record, makes no second biller call, records no second ledger debit, and returns the exact original payment reference, status, and response body.
2. **Given** a payment with `Idempotency-Key: "pay-abc-456"` is currently in-flight (`FundsHeld`, `SentToBiller`, or `Unknown`), **When** a duplicate request with the same key and identical payload arrives, **Then** PayLink returns the existing payment's current status and reference without initiating a concurrent hold or biller call.
3. **Given** an existing `Idempotency-Key: "pay-abc-123"` previously used for a `350.00 EGP` ElectroCo payment, **When** the same account reuses `"pay-abc-123"` with a different amount (`400.00 EGP`) or different biller (`AquaCo`), **Then** PayLink rejects the request with HTTP `409 Conflict` (`IDEMPOTENCY_KEY_PAYLOAD_MISMATCH`).

---

#### FR-11 — Strict Payment Lifecycle State Machine Enforcement
**Module:** Payment Processing · **Priority:** Must · **Related Hard Cases:** `HC-2`, `HC-3`, `HC-4`, `HC-5`, `HC-6`

> **As a** system architect, **I want** every payment to move strictly through the 9 transitions defined in Section 2.5 and forbid all other transitions, **so that** financial state corruption is impossible across normal and failure flows.

**Acceptance Criteria:**
1. **Given** a payment in any of the 8 valid states, **When** a legal transition from Section 4.1 is triggered (e.g., `Initiated -> FundsHeld -> SentToBiller -> Completed`), **Then** the payment state updates atomically and appends an immutable entry in `payment_state_history` recording previous state, new state, reason, actor/source, and UTC timestamp.
2. **Given** a payment in a terminal state (`Completed`, `Rejected`, or `Refunded`), **When** any internal service, delayed retry, or webhook attempts to transition it to another state (e.g., `Completed -> Failed`, `Completed -> Refunded`, `Rejected -> FundsHeld`), **Then** the State pattern rejects the transition with an invalid-transition domain error and leaves state and ledger untouched.
3. **Given** a payment currently in `Unknown`, **When** any component attempts to transition it directly to `Refunded` (bypassing `Unknown -> Failed -> Refunded`) or directly from `Initiated -> Completed`, **Then** the domain state machine blocks the illegal transition immediately.

---

#### FR-12 — Pre-Biller Funds Hold and Failure Release
**Module:** Payment Processing · **Priority:** Must · **Related Hard Cases:** `HC-1`, `HC-2`, `HC-3`, `HC-4`

> **As a** customer, **I want** PayLink to reserve my funds before calling the biller and automatically release the hold if the payment is confirmed failed, **so that** money is guaranteed during execution and returned promptly whenever a biller refuses.

**Acceptance Criteria:**
1. **Given** a payment that passes fraud and balance checks for total `202.50 EGP`, **When** it transitions `Initiated -> FundsHeld`, **Then** ledger entries move `202.50 EGP` from `availableBalance` to `heldBalance` **before** any HTTP/XML call is dispatched to the biller adapter.
2. **Given** an `AquaCo` payment in `SentToBiller` with `202.50 EGP` held, **When** AquaCo refuses with an error code (**HC-3**), **Then** the payment transitions `SentToBiller -> Failed`, automatically releases the full `202.50 EGP` hold back to `availableBalance` via ledger entries, and transitions `Failed -> Refunded`.
3. **Given** an `ElectroCo` payment in `Unknown` after a 12-second timeout (**HC-2**), **When** no refusal or reconciliation non-receipt has occurred yet, **Then** the `heldBalance` remains locked (`0.00 EGP` returned to `availableBalance`) because `Unknown` payments are never auto-refunded.

---

#### FR-20 — Support Payment Search and Full History View
**Module:** Payment Processing · **Priority:** Must · **Related Hard Cases:** `HC-7`

> **As a** Support Employee, **I want** to search any payment by its PayLink reference and inspect its complete lifecycle, ledger, biller, and notification history, **so that** I can diagnose customer disputes and reconciliation exceptions quickly.

**Acceptance Criteria:**
1. **Given** an existing payment with reference `PLK-20261123-000142` that timed out, retried once, and then completed, **When** an authenticated Support Employee searches by `PLK-20261123-000142`, **Then** PayLink returns full payment metadata (payer ID/role, biller, bill/fee/commission amounts, current state), the ordered state-transition timeline with timestamps and reasons, biller call/retry logs, linked ledger entries, and notification delivery attempts.
2. **Given** a non-existent payment reference `PLK-INVALID-999`, **When** a Support Employee searches for it, **Then** PayLink returns HTTP `404 Not Found` with a clear message.
3. **Given** an authenticated `Customer`, **When** the customer attempts to call the Support search endpoint for another customer's payment reference, **Then** PayLink returns HTTP `403 Forbidden`.

---

#### FR-27 — Customer Refund Request on Completed Payment & Support Approval
**Module:** Payment Processing · **Priority:** Could · **Related Hard Cases:** —

> **As a** customer whose completed bill payment requires post-settlement reversal (e.g., wrong meter number confirmed by biller), **I want** to submit a refund request that a Support Employee can review and approve, **so that** legitimate post-completion disputes can be resolved safely without breaking payment immutability.

**Acceptance Criteria:**
1. **Given** a payment in `Completed` state belonging to the authenticated customer and no existing approved/pending refund request for it, **When** the customer submits a refund request with a reason, **Then** PayLink creates a separate `RefundRequest` entity in state `Pending` linked to the payment reference without altering the payment's terminal `Completed` state.
2. **Given** a `Pending` `RefundRequest` for a `Completed` payment, **When** an authenticated Support Employee approves the request with a review note, **Then** the `RefundRequest` transitions to `Approved`, PayLink appends compensating ledger entries crediting the approved refund amount back to the payer's `availableBalance` (and reversing fee/commission accounts accordingly), logs an audit entry (`FR-25`), and notifies the payer.
3. **Given** a payment not in `Completed` state (e.g., `Unknown` or `Refunded`) or a payment that already has an `Approved` `RefundRequest`, **When** a customer submits a refund request, **Then** PayLink rejects it with HTTP `409 Conflict` (`REFUND_NOT_ELIGIBLE`).

---

### 5.5 Module 4 — Biller Integration (`FR-13` – `FR-15`)

#### FR-13 — Live Biller Timeout Handling and Scheduled Retries
**Module:** Biller Integration · **Priority:** Must · **Related Hard Cases:** `HC-2`

> **As a** system handling slow or unreachable utility providers, **I want** any live biller request exceeding the 10-second timeout to become `Unknown` and be re-queried automatically after 1, 5, and 15 minutes, **so that** PayLink resolves uncertain payments safely without double-paying or prematurely refunding.

**Acceptance Criteria:**
1. **Given** a configured `10-second` live-biller timeout and an `ElectroCo` mock server delayed to respond in `12 seconds` (**HC-2**), **When** PayLink dispatches a payment in `SentToBiller`, **Then** PayLink aborts waiting at `10 seconds`, transitions the payment `SentToBiller -> Unknown`, keeps funds held, and returns a response informing the customer that the payment is still being processed.
2. **Given** a payment that has entered `Unknown`, **When** the retry scheduler runs, **Then** PayLink re-queries the biller's status endpoint using the original payment reference up to `3` times at configured intervals of `1 minute`, `5 minutes`, and `15 minutes` after entering `Unknown` (never issuing a duplicate debit).
3. **Given** the 2nd status re-query (at 5 minutes) returns `"confirmed"` from ElectroCo, **When** processed, **Then** the payment transitions `Unknown -> Completed`, finalizes the hold, credits fee/commission ledgers, cancels the remaining 15-minute retry, and dispatches receipt notifications.
4. **Given** all `3` status re-queries (at 1, 5, and 15 minutes) fail or remain inconclusive, **When** the 3rd attempt finishes, **Then** the payment remains in `Unknown` with funds still held, stops active retries, and awaits nightly reconciliation (`FR-26`).

---

#### FR-14 — Asynchronous TopUpNet Callbacks and Duplicate Suppression
**Module:** Biller Integration · **Priority:** Must · **Related Hard Cases:** `HC-6`

> **As a** payment backend integrating with asynchronous mobile operators, **I want** to accept TopUpNet's delayed webhook callbacks for `"success"` or `"failed"` outcomes while safely ignoring duplicate deliveries, **so that** async top-ups finalize accurately exactly once.

**Acceptance Criteria:**
1. **Given** a `TopUpNet` payment that previously received synchronous `"accepted"` and is currently in `SentToBiller` or `Unknown`, **When** TopUpNet posts a valid authenticated callback with `status: "success"`, **Then** PayLink transitions the payment to `Completed`, settles the held funds, credits PayLink's mobile fee (and 40% agent commission if agent-initiated), triggers SMS/push notifications, and replies HTTP `200 OK`.
2. **Given** the same `TopUpNet` payment is already `Completed` from the first `"success"` callback, **When** TopUpNet delivers a second identical `"success"` callback (**HC-6**), **Then** PayLink ignores the duplicate without altering balances, ledgers, commissions, or sending duplicate notifications, logs the ignored duplicate in the audit/callback log (`FR-25`), and returns HTTP `200 OK`.
3. **Given** a `TopUpNet` payment in `SentToBiller` or `Unknown`, **When** TopUpNet posts a valid callback with `status: "failed"` and a failure reason, **Then** PayLink transitions the payment to `Failed` and then `Refunded` (releasing held funds to `availableBalance`) and dispatches failure SMS/push notifications.
4. **Given** a callback request with an invalid webhook signature/secret or an unrecognized payment reference, **When** received, **Then** PayLink rejects it with HTTP `401 Unauthorized` (invalid signature) or `404 Not Found` (unknown reference) and logs the rejected attempt.

---

#### FR-15 — Multi-Format Biller Adapter Support (3 Live Must + NetCo Optional)
**Module:** Biller Integration · **Priority:** Must · **Related Hard Cases:** `HC-2`, `HC-3`, `HC-8`

> **As a** PayLink platform operator, **I want** each biller's unique protocol and payload format encapsulated behind a uniform adapter interface, **so that** ElectroCo (REST/JSON), AquaCo (SOAP/XML), TopUpNet (Async REST/JSON), and optionally NetCo (Daily Batch CSV) interoperate cleanly with core payment logic.

**Acceptance Criteria:**
1. **Given** an `ElectroCo` electricity payment, **When** routed through the Biller Integration Factory, **Then** the ElectroCo REST/JSON adapter handles meter-number inquiry and immediate synchronous confirmation (and isolates all ElectroCo payload field names, currency units, and future v2 request-signing logic exclusively inside the ElectroCo adapter).
2. **Given** an `AquaCo` water payment, **When** routed through the Biller Integration Factory, **Then** the AquaCo SOAP-style XML adapter serializes XML requests, parses XML responses (tolerating 2–4 s normal latency within the 10 s timeout), maps AquaCo-specific error codes to domain refusal reasons (**HC-3**), and handles overpayment rejection cleanly.
3. **Given** a `TopUpNet` mobile top-up payment, **When** routed through the Biller Integration Factory, **Then** the TopUpNet async adapter submits the REST/JSON request, records the immediate `"accepted"` response, and delegates finalization to the webhook callback handler (`FR-14`).
4. **Given** a new biller (such as the optional **NetCo** daily batch CSV biller — prioritized as **Could** — or any future utility provider, **HC-8**), **When** a new adapter implementing `IBillerAdapter` and its catalog/fee configuration are added, **Then** zero files in `Accounts and Wallet`, `Payment Processing`, `Fees and Commissions`, `Fraud Checks`, `Notifications`, or `Reconciliation` need modification.

---

### 5.6 Module 5 — Fees and Commissions (`FR-16`, `FR-17`, `FR-24`)

#### FR-16 — Configurable Fee Calculation and Promotion Override
**Module:** Fees and Commissions · **Priority:** Must · **Related Hard Cases:** —

> **As a** business stakeholder, **I want** service fees calculated strictly from configured rules—including fixed, percentage-with-minimum, tiered, and single-biller promotion periods—using exact decimal arithmetic, **so that** pricing is accurate and transparent across all utilities.

**Acceptance Criteria:**
1. **Given** default Section 2.6 configuration and no active promotion, **When** fees are calculated for: (a) `ElectroCo` `350.00 EGP` -> `2.50 EGP`; (b) `AquaCo` `120.00 EGP` -> `2.50 EGP`; (c) `TopUpNet` `50.00 EGP` (`1.5% = 0.75 < min 1.00`) -> `1.00 EGP`; (d) `TopUpNet` `100.00 EGP` (`1.5%`) -> `1.50 EGP`; (e) `NetCo` (configured internet rule) `200.00 EGP` -> `2.00 EGP` and `200.01 EGP` -> `4.00 EGP`, **Then** every calculation returns the exact `decimal` value with zero floating-point rounding drift.
2. **Given** an active promotion configured for `ElectroCo` with `start <= now <= end`, **When** fees are calculated during that window, **Then** `ElectroCo` returns a service fee of `0.00 EGP`, while `AquaCo` still returns `2.50 EGP` and `TopUpNet` retains its `1.5%` (min `1.00 EGP`) rule.
3. **Given** the promotion's configured `end` timestamp has passed, **When** a new `ElectroCo` inquiry or payment is initiated, **Then** the service fee automatically reverts to `2.50 EGP` without requiring a restart or deployment.

---

#### FR-17 — Agent Bill Payment and Commission Settlement
**Module:** Fees and Commissions · **Priority:** Should · **Related Hard Cases:** —

> **As a** Retail Agent, **I want** to pay a utility bill on behalf of a walk-in cash customer using my own PayLink wallet and earn 40% of the service fee once the payment completes, **so that** my shop is compensated reliably for processing customer bills.

**Acceptance Criteria:**
1. **Given** an authenticated `Agent` with `availableBalance = 1,000.00 EGP` paying a `350.00 EGP` `ElectroCo` bill (`serviceFee = 2.50 EGP`, total `352.50 EGP`) on behalf of a walk-in customer, **When** the payment transitions `Initiated -> FundsHeld -> SentToBiller -> Completed`, **Then** `352.50 EGP` is held and settled from the **Agent's wallet**, and upon `Completed`, PayLink appends an `AGENT_COMMISSION` credit ledger entry of `1.00 EGP` (`40% x 2.50 EGP`) to the **Agent's wallet**, leaving the Agent's `availableBalance = 648.50 EGP`.
2. **Given** an Agent-initiated payment that transitions to `Rejected`, `Failed -> Refunded`, or remains in `Unknown`, **When** its ledger is inspected, **Then** `0.00 EGP` commission is credited to the Agent's wallet (commission is credited **only** upon reaching `Completed`).
3. **Given** an Agent-initiated payment for a biller currently under a `0.00 EGP` promotion, **When** the payment completes, **Then** the computed commission is `40% x 0.00 EGP = 0.00 EGP` and no positive commission ledger entry is created.

---

#### FR-24 — Runtime Admin Configuration of Fees and Limits
**Module:** Fees and Commissions · **Priority:** Should · **Related Hard Cases:** `HC-8`

> **As an** Admin, **I want** to edit service fee schedules, promotion windows, commission percentages, and transaction/velocity limits through an admin interface without redeploying the backend, **so that** PayLink can adapt rapidly to pricing or regulatory changes.

**Acceptance Criteria:**
1. **Given** an authenticated Admin updates `ElectroCo`'s fixed fee from `2.50 EGP` to `3.00 EGP` or sets a promotion on `AquaCo` with valid start/end timestamps, **When** the configuration update is saved, **Then** new bill inquiries and payments immediately apply the updated values with zero application restart, while already in-flight or `Completed` payments retain the fee snapshot captured at initiation.
2. **Given** an authenticated Admin updates daily limits, single-payment min/max, or velocity thresholds, **When** saved, **Then** the Fraud Checks rule chain immediately enforces the updated configuration and writes an immutable audit log entry (`FR-25`) recording actor, timestamp, old value, new value, and reason.
3. **Given** an Admin submits invalid configuration values (e.g., negative fee, promotion end date earlier than start date, `minSinglePayment > maxSinglePayment`, or activating promotions on two billers simultaneously), **When** submitted, **Then** PayLink rejects the update with HTTP `400 Bad Request` and preserves the prior valid configuration.

---

### 5.7 Module 6 — Notifications (`FR-22` – `FR-23`)

#### FR-22 — SMS and Push Notifications on Payment Completion and Failure
**Module:** Notifications · **Priority:** Must · **Related Hard Cases:** `HC-3`, `HC-5`

> **As a** customer, **I want** to receive both an SMS and a push notification whenever my payment completes or fails, **so that** I have immediate confirmation of my receipt or a clear explanation if my payment failed and was refunded.

**Acceptance Criteria:**
1. **Given** a payment transitions to `Completed`, **When** the payment-completed event is published, **Then** the Notifications module asynchronously dispatches both an SMS and a Push notification rendered from configured templates containing the payment reference, biller name, bill amount, service fee, total charged, and timestamp.
2. **Given** an `AquaCo` payment is refused with an error code (`SentToBiller -> Failed -> Refunded`, **HC-3**), **When** the failure/refund event is published, **Then** the customer receives both an SMS and a Push notification stating the payment reference, the clear biller refusal reason, and confirmation that the held funds were released back to the wallet.
3. **Given** the SMS provider is completely unavailable when a payment completes (**HC-5**), **When** payment confirmation executes, **Then** the payment still commits in `Completed` state with zero error returned to the payer, while the Push notification proceeds independently and the SMS enters the retry workflow (`FR-23`).

---

#### FR-23 — Failed Notification Retries and Undelivered Tracking
**Module:** Notifications · **Priority:** Should · **Related Hard Cases:** `HC-5`

> **As a** reliable messaging subsystem, **I want** failed SMS, email, or push deliveries to be retried up to 3 times before being marked `Undelivered`, **so that** transient provider glitches are absorbed cleanly and persistent failures remain visible to Support.

**Acceptance Criteria:**
1. **Given** an SMS notification fails on initial send because the SMS gateway returns HTTP `503` (**HC-5**), **When** the notification retry worker executes and the gateway recovers on retry attempt #2, **Then** the notification transitions to `Delivered`, records `retryCount = 2` (3 total delivery attempts) and delivery timestamp, and stops further retries.
2. **Given** an SMS or email provider remains down across all `3` retry attempts (**HC-5**), **When** retry #3 fails, **Then** the notification status transitions to `Undelivered` with `retryCount = 3` (4 total delivery attempts) and the last provider error captured, stops retrying, and becomes visible in Support's payment history view (`FR-20`).
3. **Given** a notification marked `Undelivered`, **When** inspecting the linked payment and wallet ledger, **Then** the payment status (`Completed` or `Refunded`) and wallet balances remain completely unaffected.

---

### 5.8 Module 7 — Fraud Checks (`FR-18`, `FR-19`, `FR-21`)

#### FR-18 — Single-Payment and Daily Cumulative Limit Enforcement
**Module:** Fraud Checks · **Priority:** Must · **Related Hard Cases:** —

> **As a** compliance-driven payment system, **I want** to reject any payment violating single-payment bounds (5–10,000 EGP) or the payer's daily limit (5,000 EGP Basic / 30,000 EGP Verified) evaluated on the bill amount only, **so that** financial exposure stays within regulatory limits.

**Acceptance Criteria:**
1. **Given** a `Basic` customer submits a bill payment with `billAmount = 4.99 EGP` or `billAmount = 10,000.01 EGP`, **When** the Fraud Checks chain runs, **Then** the payment transitions `Initiated -> Rejected` with clear reason `BELOW_MIN_SINGLE_PAYMENT` or `EXCEEDS_MAX_SINGLE_PAYMENT`, zero funds are held, and the biller is not called.
2. **Given** a `Basic` customer with `0.00 EGP` spent today submits an `ElectroCo` bill with `billAmount = 5,000.00 EGP` and `serviceFee = 2.50 EGP` (total `5,002.50 EGP`), **When** the Fraud Checks chain runs, **Then** because limits apply strictly to the **bill amount only** (`5,000.00 <= 5,000.00`), the daily limit check passes (provided wallet `availableBalance >= 5,002.50 EGP`).
3. **Given** a `Basic` customer who already has `3,000.00 EGP` in `Completed` bills and `1,500.00 EGP` in an `Unknown` (held) bill today (`Africa/Cairo` day), **When** the customer submits a new bill of `600.00 EGP` (`4,500.00 + 600.00 = 5,100.00 > 5,000.00`), **Then** the payment transitions `Initiated -> Rejected` with clear reason `DAILY_LIMIT_EXCEEDED` showing remaining daily allowance (`500.00 EGP`).
4. **Given** a `Verified` customer with `25,000.00 EGP` in `Completed` bill amounts today submits a `5,000.00 EGP` bill (total `30,000.00 EGP`), **When** checked, **Then** the daily limit check passes; a subsequent `5.00 EGP` bill on the same day is `Rejected` (`DAILY_LIMIT_EXCEEDED`).

---

#### FR-19 — Payment Velocity Check and Automatic 10-Minute Block
**Module:** Fraud Checks · **Priority:** Should · **Related Hard Cases:** —

> **As a** fraud-prevention mechanism, **I want** to detect when an account submits more than 5 payment attempts within 60 seconds and automatically block the account for 10 minutes, **so that** compromised credentials or scripted abuse are halted immediately.

**Acceptance Criteria:**
1. **Given** an active account that has submitted `5` distinct payment attempts within the last `60 seconds`, **When** the 5th attempt runs, **Then** the velocity check passes (`5 <= 5` allowed).
2. **Given** the same account submits a `6th` payment attempt still within that rolling `60-second` window, **When** the Fraud Checks chain runs, **Then** the 6th payment transitions `Initiated -> Rejected` (`VELOCITY_LIMIT_EXCEEDED`), the account is automatically blocked for `10 minutes` (configurable), an audit entry is recorded (`FR-25`), and any already in-flight `SentToBiller`/`Unknown` payments continue settling undisturbed.
3. **Given** the account is currently within its `10-minute` velocity block window, **When** a new payment is attempted, **Then** PayLink immediately rejects it (`ACCOUNT_BLOCKED`) including the UTC expiry timestamp; once the 10-minute window elapses, new payment attempts are automatically allowed again.

---

#### FR-21 — Support Manual Account Block and Unblock
**Module:** Fraud Checks · **Priority:** Should · **Related Hard Cases:** —

> **As a** Support Employee, **I want** to manually block a suspicious or compromised account and unblock a verified account, **so that** I can protect customer funds during fraud investigations or restore legitimate access.

**Acceptance Criteria:**
1. **Given** an active customer or agent account, **When** an authenticated Support Employee issues a block request with a mandatory reason (e.g., `"Suspected account takeover"`), **Then** the account status becomes `Blocked`, all subsequent payment initiation requests transition `Initiated -> Rejected` (`ACCOUNT_BLOCKED`), and an audit log entry (`FR-25`) records Support ID, timestamp, and reason.
2. **Given** a blocked account (either manually blocked or velocity-blocked), **When** an authenticated Support Employee unblocks it with a mandatory reason, **Then** the account status returns to `Active`, new payments are permitted immediately, and an audit log entry is recorded.
3. **Given** a blocked account with an existing payment already in `SentToBiller` or `Unknown`, **When** the biller confirms or refuses that payment, **Then** settlement/refund processing still completes normally and the account owner retains read-only access to view wallet balances and history.

---

### 5.9 Module 8 — Reconciliation, Audit & Reporting (`FR-25`, `FR-26`, `FR-28`)

#### FR-25 — Immutable Audit Log for Money Movements and Admin Actions
**Module:** Reconciliation & Audit (Cross-Cutting) · **Priority:** Must · **Related Hard Cases:** `HC-6`, `HC-7`

> **As a** compliance auditor, **I want** every money movement and every administrative or support action written to an immutable audit log recording who, when, and why, **so that** PayLink maintains 100% financial and operational accountability.

**Acceptance Criteria:**
1. **Given** any money movement (top-up, hold, settlement debit, fee income credit, agent commission credit, hold release, or approved post-completion refund), **When** committed, **Then** PayLink persists an append-only `audit_logs` entry containing `actorId`, `actorRole` (or `SYSTEM`), UTC timestamp (`when`), `actionType`, `entityType`, `entityReference`, exact monetary amount, and `reason` (`why`).
2. **Given** any Admin or Support action (biller create/edit/disable, fee/limit/promotion config edit, KYC tier upgrade, account block/unblock, refund approval, or ignored duplicate TopUpNet callback per **HC-6**), **When** executed, **Then** an audit log entry is persisted with before/after snapshot metadata and reason.
3. **Given** any user role (including `Admin`), **When** attempting to edit or delete existing `audit_logs` records through the API, **Then** no mutation endpoints exist and records remain append-only.

---

#### FR-26 — Daily Reconciliation Report from Settlement Files
**Module:** Reconciliation & Audit · **Priority:** Should · **Related Hard Cases:** `HC-7`

> **As a** finance operations and Support team, **I want** PayLink to ingest each biller's nightly settlement file, compare it against internal payment records, and produce a daily discrepancy report, **so that** mismatched or unresolved payments are identified and resolved promptly.

**Acceptance Criteria:**
1. **Given** a nightly settlement file uploaded/ingested for `ElectroCo` containing 100 settled payments matching PayLink's `Completed` records by payment reference and exact decimal bill amount, **When** reconciliation executes, **Then** PayLink generates a `DailyReconciliationReport` for that `Africa/Cairo` date showing `matchedCount = 100` and `discrepancyCount = 0`.
2. **Given** the nightly settlement file lists payment `PLK-20261123-000501` as settled by the biller, whereas PayLink recorded that payment as `Failed` / `Refunded` (**HC-7**), **When** reconciliation runs, **Then** PayLink flags `PLK-20261123-000501` in the reconciliation report with discrepancy type `BILLER_SETTLED_PAYLINK_FAILED` and high severity for Support review, without illegally mutating the terminal `Refunded` payment state.
3. **Given** a payment still in `Unknown` state after 3 retries (`FR-13`) for that reconciliation date, **When** the settlement file includes it with matching amount, **Then** PayLink transitions `Unknown -> Completed` (finalizing hold, fee, and commission); conversely, **When** the settlement file confirms the payment is absent, **Then** PayLink transitions `Unknown -> Failed -> Refunded` (releasing held funds) and logs the reconciliation resolution in the audit trail.
4. **Given** a settlement file row with a mismatched amount (`350.00 EGP` vs `340.00 EGP`) or a payment marked `Completed` in PayLink but absent from the biller's file, **When** reconciliation runs, **Then** each case is explicitly categorized (`AMOUNT_MISMATCH` or `PAYLINK_COMPLETED_MISSING_IN_BILLER`) in the report for Support follow-up.

---

#### FR-28 — Admin Daily Operational & Financial Totals Report
**Module:** Reconciliation & Audit · **Priority:** Could · **Related Hard Cases:** —

> **As an** Admin, **I want** to view daily totals of payments processed, service fees earned, agent commissions paid, and payment failures broken down per biller, **so that** management can monitor revenue and spot biller reliability issues at a glance.

**Acceptance Criteria:**
1. **Given** a completed business day (`Africa/Cairo` date) containing `Completed` and `Failed`/`Rejected` payments across ElectroCo, AquaCo, and TopUpNet, **When** an authenticated Admin requests the daily summary for that date, **Then** PayLink returns exact `decimal` totals for: completed payment count, total bill volume, total service fees earned, total agent commissions paid, and failure/rejection counts grouped by biller.
2. **Given** an Admin filters the daily report by a single biller (e.g., `AquaCo`), **When** queried, **Then** the returned aggregates reflect only `AquaCo` records for that date.
3. **Given** a date with zero transactions, **When** queried by an Admin, **Then** PayLink returns HTTP `200 OK` with `0` counts and `0.00` EGP totals rather than an error.

---

## 6. Non-Functional Requirements (NFRs)

Per Section 3.3 of the Student Brief, all **6 expected NFRs** (`NFR-1` to `NFR-6`) carry explicit measurable targets and concrete verification methods, supplemented by **2 supporting fintech NFRs** (`NFR-7` and `NFR-8`).

| ID | Quality Attribute | Measurable Target | Verification & Measurement Method |
|---|---|---|---|
| **NFR-1** | **Correctness** *(Expected)* | **0 double charges** and **0 negative wallet balances** across all concurrency, idempotency, and duplicate-callback scenarios; **100% parity** between derived wallet balances and ledger sums | Automated xUnit integration tests executing concurrent wallet debits (`HC-4`), duplicate `Idempotency-Key` replays (`HC-1`), and duplicate TopUpNet callbacks (`HC-6`) against Microsoft SQL Server on every CI run |
| **NFR-2** | **Performance** *(Expected)* | Sustain **>= 100 payments/second (100 TPS) continuously for 1 minute** (>= 6,000 payments) against local mock billers with 0% unexpected 5xx errors; p95 internal PayLink overhead (excluding mock biller delay) `<= 250 ms` | Automated load test (k6 or NBomber) executed against the Docker Compose stack (ASP.NET Core 10 + Microsoft SQL Server + mock billers); exported summary report recording achieved TPS, error rate, and p95 latency |
| **NFR-3** | **Resilience** *(Expected)* | **0% payment failure rate** and **< 10% latency degradation** on healthy billers when one biller suffers a 100% outage or >10 s timeouts; **0% payment completion failure** during a 100% SMS/Push outage (`HC-5`) | Automated fault-injection tests injecting 12 s delays (`HC-2`) or HTTP 500s into ElectroCo mock while concurrently verifying 100% success on AquaCo/TopUpNet; mock SMS returning HTTP 503 while verifying payment commits `Completed` and retries SMS 3 times |
| **NFR-4** | **Modifiability** *(Expected)* | Adding a new biller (`HC-8`) or migrating to **ElectroCo API v2** (Phase 2: renamed fields, piasters, request signing) modifies **only** the `Biller Integration` module and configuration (**0 files modified** in the other 7 modules) | Git diff audit in the Phase 2 change-request PR/report verifying touched paths stay within `BillerIntegration/` and config files; automated architecture boundary tests (`ArchitectureTests` / `NetArchTest`) in CI enforcing zero reverse dependencies |
| **NFR-5** | **Auditability** *(Expected)* | **100% of money movements** and **100% of Admin/Support actions** produce an immutable audit record capturing `who` (actor ID/role), `when` (UTC ISO-8601 timestamp), and `why` (action/reason & entity reference) | Automated CI integration suite executing every ledger-mutating and administrative workflow and asserting a 100% 1:1 match between financial/admin events and `audit_logs` records |
| **NFR-6** | **Testability** *(Expected)* | **>= 70% line coverage on domain logic** measured automatically in CI; **100% (8/8) of Section 2.7 Hard Cases** verified by deterministic automated tests; Red-Green-Refactor TDD commit history for >= 3 Phase 2 features | `dotnet test --collect:"XPlat Code Coverage"` (Coverlet) with ReportGenerator in GitHub Actions CI reporting domain-assembly line coverage (failing build if `< 70%`) plus dedicated Hard Case integration test report |
| **NFR-7** | **Financial Precision & Decimal Integrity** *(Supporting)* | **0 occurrences** of `float`/`double` in monetary domain types, DTOs, calculators, or DB schemas; 100% exact `decimal` / `decimal(18,2)` arithmetic with deterministic `MidpointRounding.AwayFromZero` | Static analysis / code review check on domain & schema definitions; unit tests on fractional `1.5%` mobile fees and `40%` agent commissions asserting `0.00 EGP` rounding drift |
| **NFR-8** | **Security & Role-Based Access Control** *(Supporting)* | **100% of protected endpoints** enforce JWT authentication and RBAC (`Customer`, `Agent`, `Support`, `Admin`); password hashes via Argon2id/BCrypt; HMAC/secret verification on TopUpNet callbacks; 0 plaintext secrets or PII in Git/AI logs | Automated API security tests asserting `401 Unauthorized` without tokens and `403 Forbidden` on cross-role/cross-wallet access attempts; webhook signature rejection test |

---

## 7. Ambiguities, AI Questions & Resolved Decisions

During requirements analysis and AI-assisted review of the Student Brief, the team identified **12 concrete domain and architectural ambiguities**. Each ambiguity was resolved explicitly so Members 2, 3, and 4 build against one unambiguous specification.

| ID | Ambiguity / Question Surfaced | Final Decision | Engineering Rationale |
|---|---|---|---|
| **AM-01** | Do daily payment limits (`5,000 / 30,000 EGP`) and single-payment bounds (`5–10,000 EGP`) apply to the **bill amount only** or to **bill amount + service fee**? | **Bill amount only** (service fee excluded from limit checks). | Prevents surprising rejections at exact boundaries (e.g., a Basic user paying a `5,000.00 EGP` bill whose total is `5,002.50 EGP`). Wallet balance availability and holds still cover the full `bill_amount + service_fee`. |
| **AM-02** | When a Retail Agent pays a bill on behalf of a walk-in customer (`FR-17`), whose wallet is debited, and when is the 40% commission credited? | Debit the **Agent's own wallet** (`bill_amount + service_fee`); credit **40% of the service fee** to the **Agent's wallet** **only when** the payment transitions to `Completed`. | Matches Egyptian retail terminal workflows (customer hands cash to the shop agent). Crediting commission strictly on `Completed` guarantees zero commission leakage on `Rejected`, `Failed`, or unresolved `Unknown` payments. |
| **AM-03** | Should Phase 1/2 include the two extra modules (*Fraud Checks*, *Reconciliation*) and the batch biller (*NetCo*)? | Include **all 8 modules** (6 core + Fraud Checks & Reconciliation). Implement **3 live billers** (ElectroCo, AquaCo, TopUpNet) as **Must**; document **NetCo (batch CSV)** as **Optional / Could** per `FR-15`, while keeping its tiered fee rules in configuration. | Covers `FR-18`, `FR-19`, `FR-26`, `HC-7`, and Phase 2's required event-driven evolution of Reconciliation without over-committing Phase 2 to a 4th mock transport protocol while still proving tiered fee support. |
| **AM-04** | Which backend framework, client UI, and relational database engine should be locked in Phase 1? | **Resolved & Locked (`ADR-001`–`ADR-003`):** **`.NET 10 (ASP.NET Core 10)`** (`net10.0`, Modular Monolith + Clean Architecture per `ADR-002`/`ADR-003`) + **`React`** (`src/Frontend/`) + **`Microsoft SQL Server`** (`EF Core SQL Server` provider, >=10 tables, locked per accepted `ADR-001`). | C# native `decimal` prevents floating-point money errors; ASP.NET Core 10 handles >=100 TPS cleanly; Microsoft SQL Server provides native `decimal(18,2)`, UTC `datetime2`, ACID transactions, and explicit concurrency control for atomic wallet holds (`HC-4`). |
| **AM-05** | Do in-flight (`FundsHeld`, `SentToBiller`) and `Unknown` payments count toward a payer's daily limit? | **Yes.** `FundsHeld`, `SentToBiller`, `Unknown`, and `Completed` count toward the daily cumulative total; `Rejected` and `Refunded` do not. | Prevents limit-bypass exploits where a user fires rapid payments during a biller slowdown before prior ones settle. If an `Unknown` payment later becomes `Failed -> Refunded`, its daily quota is immediately freed. |
| **AM-06** | What commission does an Agent earn when paying a bill for a biller currently on a `0.00 EGP` promotion (`FR-16` + `FR-17`)? | **0.00 EGP commission** (`40% x 0.00 EGP = 0.00 EGP`; no commission credit ledger entry created). | Keeps agent commission strictly tied to collected service-fee revenue so PayLink does not incur unbudgeted negative margins during promotional campaigns. |
| **AM-07** | If an account is blocked (velocity rule `FR-19` or Support `FR-21`), what happens to payments already in `SentToBiller` or `Unknown`? | Blocking prevents **new** payment initiations only (`Initiated -> Rejected`); already in-flight payments finish normal settlement, retries, callbacks, and reconciliation. | Aborting settlement on an already-dispatched biller call would strand held money and create guaranteed reconciliation mismatches with external utilities. |
| **AM-08** | How does `FR-27` (refund of a `Completed` payment) coexist with Section 2.5 stating that `Completed` is a **final** state? | Keep `Completed` strictly immutable. Model `FR-27` as a separate **`RefundRequest`** entity (`Pending -> Approved / Rejected`); Support approval appends compensating credit ledger entries linked to the original payment reference. | Preserves 100% compliance with Section 2.5's closed state machine and standard double-entry accounting (adjustments are appended, never rewriting historical settled state). |
| **AM-09** | How are `Idempotency-Key` values (`FR-10`) scoped, retained, and validated if reused with a different payload? | Scoped per **`(account_id, idempotency_key)`** (24-hour configurable retention) with a SHA-256 payload fingerprint. Identical payload replays return the original result; mismatched payloads return **`409 Conflict`**. | Prevents cross-user key collisions and catches buggy client retries that accidentally reuse an old key for a different bill or amount. |
| **AM-10** | Which timezone anchors daily payment limits, promotion windows, daily admin totals (`FR-28`), and nightly reconciliation (`FR-26`)? | Store all timestamps internally as **UTC `datetime2`** in Microsoft SQL Server; compute business-day boundaries (`00:00`–`23:59:59`) in **`Africa/Cairo`** (Egypt local time, UTC+2 / DST-aware). | Aligns customer limit resets and nightly utility settlement cutoffs with Egyptian business days while avoiding timezone-offset bugs in distributed servers. |
| **AM-11** | Does TopUpNet's synchronous `"accepted"` reply require adding a new `"Accepted"` state to the payment state machine? | **No.** Remain strictly within Section 2.5's 8 states: stay in `SentToBiller` with an `externalAckReceived` metadata flag; transition to `Completed`/`Failed` if callback arrives within 10 s, or via `Unknown -> Completed / Failed` if it arrives later. | Strictly honors Section 2.5 ("allow only the transitions below") while supporting asynchronous webhooks seamlessly. |
| **AM-12** | How should PayLink handle AquaCo's rule rejecting overpayments above the billed amount and fractional decimal rounding? | Validate submitted AquaCo amounts against the inquired bill amount upfront (`OVERPAYMENT_NOT_ALLOWED`) and still map AquaCo XML refusals cleanly (`SentToBiller -> Failed -> Refunded`). Round all calculated fees/commissions to `0.01 EGP` using **`MidpointRounding.AwayFromZero`**. | Prevents avoidable XML round-trips on overpayments while guaranteeing exact penny-level consistency between C# domain math and Microsoft SQL Server `decimal(18,2)`. |

---

## 8. Phase 1 Cross-Artifact Alignment & Verification Summary

All four Phase 1 deliverables under the unified `docs/` hierarchy — `docs/requirements.md`, `docs/design/` (7 PlantUML source files), `docs/adr/` (`ADR-001`–`ADR-003`), and `docs/prompt-log.md` — together with the Phase 1 DevOps and `.NET 10` runtime skeleton (`docs/phase-1.md`, `docs/architecture.md`, `docs/infrastructure.md`, `docker-compose.yml`) have been verified as mutually consistent for the `phase-1` submission tag.

### 8.1 Verified Cross-Artifact Invariants

| Alignment Area | Verified Phase 1 Contract Across All Artifacts | Aligned Deliverables |
|---|---|---|
| **Payment Lifecycle (§2.5)** | Strictly **8 states** (`Initiated`, `FundsHeld`, `Rejected`, `SentToBiller`, `Completed`, `Failed`, `Unknown`, `Refunded`) and **9 legal transitions**; terminal states `Completed`, `Rejected`, and `Refunded`; zero auto-refund from `Unknown`; no invented intermediate states (such as `AwaitingBillerConfirmation` — TopUpNet `"accepted"` is recorded as metadata while in `SentToBiller`); post-completion refunds (`FR-27`) modeled via separate `RefundRequest` compensating ledger entries | `docs/requirements.md` (§4.1, `FR-11`, `AM-08`, `AM-11`), `docs/design/state/payment-state.puml`, `docs/design/sequence/pay-bill.puml`, `docs/design/sequence/failed-payment-hold-release.puml`, `docs/design/class/paylink-domain-class.puml` |
| **Verification Tiers & Business Rules (§2.6)** | Strictly **2 verification tiers**: `Basic` (`5,000.00 EGP/day`) and `Verified` (`30,000.00 EGP/day`), applied to bill amount only; single-payment bounds `5.00–10,000.00 EGP`; configurable fee strategies (fixed `2.50 EGP`, `1.5%` min `1.00 EGP`, tiered `2.00 / 4.00 EGP`, single-biller `0.00 EGP` promotion); `40%` agent commission credited on `Completed` only; velocity rule `>5` attempts in `60 s` -> `10 min` block; `10 s` live-biller timeout; `1/5/15 min` retries; `3` notification retries -> `Undelivered` | `docs/requirements.md` (§4.2, `FR-1`–`FR-28`, `AM-01`–`AM-12`), `docs/design/use-case/paylink-use-case.puml`, `docs/design/class/paylink-domain-class.puml`, `docs/design/er/paylink-er.puml` |
| **Database, Types & Ledger Integrity (`ADR-001`)** | **Microsoft SQL Server** (`EF Core SQL Server` provider); exact money types — C# `decimal` / SQL Server `DECIMAL(18,2)` rounded via `MidpointRounding.AwayFromZero` (zero `float`/`double`); UTC `DATETIME2` timestamps with `Africa/Cairo` business-day cutoffs; `Guid` / `UNIQUEIDENTIFIER` primary keys across domain and schema; append-only `LedgerEntries` with derived wallet balances (**no mutable balance columns on `Wallets`**); `UNIQUE(AccountId, IdempotencyKey)` enforcing idempotent payment processing (`FR-10`, `HC-1`) | `docs/adr/ADR-001-database-engine.md`, `docs/requirements.md` (§1.3, §2.2, `FR-5`, `FR-10`, `NFR-1`, `NFR-7`, `AM-04`, `AM-09`, `AM-10`), `docs/design/class/paylink-domain-class.puml`, `docs/design/er/paylink-er.puml` |
| **Modular Monolith & DevOps Skeleton (`ADR-002`, `ADR-003`)** | One deployable `.NET 10` (`PayLink.Api`) host + 8 isolated modules (`AccountsWallet`, `BillerCatalog`, `PaymentProcessing`, `BillerIntegration`, `FeesCommissions`, `Notifications`, `FraudChecks`, `Reconciliation`) with `Domain` / `Application` / `Infrastructure` projects + `BuildingBlocks` + `src/Frontend/` (`React`) + `mock-billers/{AquaCo,ElectroCo,TopUpNet}`; zero direct module-to-module internal project references; Phase 1 `docker compose up` boots `PayLink.Api`, React/Nginx frontend, and SQL Server (persistent `sqlserver_data` volume), with mock billers wired into Compose in Phase 2 | `docs/adr/ADR-002-modular-monolith.md`, `docs/adr/ADR-003-module-communication.md`, `docs/design/component/paylink-modular-monolith.puml`, `docs/phase-1.md`, `docs/architecture.md`, `docs/infrastructure.md`, `docker-compose.yml` |
| **Consolidated AI Prompt Log (Page 14 Schema)** | All **4 team members'** Phase 1 entries — Member 1 (Requirements), Member 2 (Design & ADRs), Member 3 (DevOps & Skeleton), and Member 4 (QA & Cross-Artifact Review) — consolidated in `docs/prompt-log.md` adhering to the exact Page-14 7-column schema with honest accept/reject/fix verdicts | `docs/prompt-log.md` |

### 8.2 Verified Phase 1 Deliverable Inventory

- **Requirements Pack:** `docs/requirements.md` (and PDF submission `docs/Phase1_Requirements_Pack.pdf`) — all 28 functional requirements (`19 Must`, `7 Should`, `2 Could`), 8 measurable NFRs, 12 resolved ambiguities, exact §2.5 state machine, exact §2.6 business rules, and 8 Hard Cases (`HC-1`–`HC-8`).
- **Design Pack (`docs/design/` — 7 PlantUML source files):**
  - `docs/design/use-case/paylink-use-case.puml`
  - `docs/design/class/paylink-domain-class.puml`
  - `docs/design/component/paylink-modular-monolith.puml`
  - `docs/design/sequence/pay-bill.puml`
  - `docs/design/sequence/failed-payment-hold-release.puml`
  - `docs/design/state/payment-state.puml`
  - `docs/design/er/paylink-er.puml`
- **Architecture Decision Records (`docs/adr/`):** `ADR-001-database-engine.md` (`Accepted (Phase 1 Final)`), `ADR-002-modular-monolith.md` (`Accepted (Phase 1 Baseline)`), and `ADR-003-module-communication.md` (`Accepted (Phase 1 Baseline)`).
- **Consolidated Prompt Log:** `docs/prompt-log.md` consolidating all 4 team members' entries in the Page-14 7-column schema.
- **DevOps & Runtime Foundation:** Protected `main` branch, `.NET 10` modular monolith + `React` skeleton, `docker-compose.yml` (`PayLink.Api`, React/Nginx, Microsoft SQL Server), `mock-billers/` scaffolds, GitHub Actions CI, and operational notes (`docs/phase-1.md`, `docs/architecture.md`, `docs/infrastructure.md`).

### 8.3 Phase 2 Implementation Baseline

Phase 2 domain implementation, EF Core SQL Server migrations, mock-biller Compose wiring, event-driven evolution of `Notifications` and `Reconciliation`, ElectroCo API v2 adaptation (`NFR-4`), automated Hard Case (`HC-1`–`HC-8`) and `>= 70%` domain-coverage test suites (`NFR-6`), and `100 TPS` load testing (`NFR-2`) build directly on the finalized Phase 1 contracts above.
