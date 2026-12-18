# Zeyad Abdel-Monem — Phase 2 Task Plan

> **Role:** Product Core, Data & Biller Integration Lead  
> **Owns:** BuildingBlocks, SQL Server data layer, AccountsWallet, BillerCatalog, BillerIntegration  
> **Global status and contribution history:** [`state.md`](../../state.md)

## Working Agreement

- Task IDs are stable references shared with the global register.
- `[x]` means the acceptance criteria are met; `[ ]` means unfinished. Add `Status: IN PROGRESS` or `Status: BLOCKED` beside a task when applicable.
- Before marking a task complete, update the matching `state.md` row and add a dated Progress Log entry with evidence.
- Lock shared contracts before dependent modules integrate; preserve the ElectroCo v2 isolation gate.

## Tasks

- [x] **ZE-01 — Shared BuildingBlocks contracts**
  - Define cross-module interfaces and the base dependency-boundary test.
  - **Evidence:** Shared contracts (`IWalletOperations` including backward-compatible commission/capture overloads, `IBillerCatalog`, `IBillerGateway`, `IFeeCalculator`, `IFraudAssessment`, `IAuditLogger`, `IIntegrationEventPublisher`, `PaymentCompletedIntegrationEvent`, `PaymentFailedRefundedIntegrationEvent`, `IDateTimeProvider` with `CairoBusinessDay` bounds) and `BuildingBlocksDependencyTests` pass (`2/2`).

- [x] **ZE-02 — SQL Server schema and migrations**
  - Complete module EF Core DbContexts (`AccountsWalletDbContext`, `BillerCatalogDbContext`, `BillerIntegrationDbContext`), versioned migrations, and idempotent seeders for 11 normalized tables (`Accounts`, `AgentProfiles`, `Wallets`, `WalletHolds`, `LedgerEntries`, `Billers`, `BillerServices`, `BillerRequiredFields`, `BillerTransactions`, `BillerCallbackLogs`, `BillerRetrySchedules`).
  - **Evidence:** `AlignAccountsWalletWithErd`, `AlignBillerCatalogWithErd`, and `InitialBillerIntegration` migrations generated; `DECIMAL(18,2)`, UTC `datetime2`, `ROWVERSION` on `Wallets`, unique indexes (`Email`, `PhoneNumber`, `AgentCode`, `AccountId`, `LedgerEntries.Reference`, `BillerCode`, `BillerTransactions.PaymentReference`, filtered `[IsDuplicate] = 0` callbacks), and `AccountsWalletSeeder`/`BillerCatalogSeeder` verified by `PayLink.UnitTests` (`11/11` passing). Note: `IdempotencyRecords` (`UNIQUE(AccountId, IdempotencyKey)`) is owned by `PaymentProcessing`, and `PayLink.Api` startup migration/seed execution is wired under `YO-05`.

- [x] **ZE-03 — AccountsWallet persistence foundation**
  - **Evidence carried forward:** Existing snapshot records persistence entities, configurations, initial migration, and module registration.

- [x] **ZE-04 — Wallet/account behavior and TDD Feature #1**
  - Implement registration, BCrypt password hashing, account tiers, wallet summary/ledger, simulated top-ups, and wallet operations.
  - Derive balances from append-only ledger entries; do not add mutable balance columns to `Wallets`.
  - **Evidence:** Registration creates `Basic` accounts and wallets, BCrypt password hashing and JWT role claims are registered, and the account verification, wallet summary, paginated ledger, card top-up, and agent cash top-up endpoints are mapped. Ledger balances are computed with SQL `SUM`; wallet mutations run in a SQL Server `Serializable` transaction with `UPDLOCK, ROWLOCK`. HC-4 and ledger tests are in `WalletLedgerAndHoldTests`. The required non-squashed TDD history is `258c96e` (`[RED]`), `f2121b3` (`[GREEN]`), and `a5a0be6` (`[REFACTOR]`).

- [x] **ZE-05 — BillerCatalog persistence foundation**
  - **Evidence carried forward:** Existing snapshot records persistence entities, configurations, initial migration, and module registration.

- [x] **ZE-06 — BillerCatalog behavior**
  - Implement customer discovery of active billers/services and required input schemas; add admin create/edit/enable/disable behavior.
  - **Evidence:** `IBillerCatalog` is implemented by `BillerCatalogService`; active-service lookup validates required fields and `amount` min/max bounds. `BillersEndpoints` exposes anonymous active catalog discovery plus Admin-only CRUD and enable/disable endpoints for billers and services. Coverage includes required-field and amount-bound tests in `BillerCatalogServiceTests`; commits are `ea733cb`, `5bde294`, and `c41bfce`.

- [x] **ZE-07 — Biller v1 integrations**
  - Implement ElectroCo REST/JSON, AquaCo SOAP/XML serialization, overpayment/fault mapping, and TopUpNet async acceptance with signed callback processing.
  - **Evidence:** `ElectroCoAdapter`, `AquaCoAdapter`, and `TopUpNetAdapter` implement the protocol boundary behind `IBillerAdapter`/`IBillerGateway`. Signed TopUpNet callbacks are logged idempotently and forwarded only once. `BillerIntegrationWorkflowTests` covers timeout scheduling (HC-2), AquaCo refusal mapping (HC-3), and duplicate callback handling (HC-6). Commits: `742f2ca`, `f68558e`, `369cd9a`.

- [x] **ZE-08 — Timeout and retry commands**
  - Enforce a 10-second biller timeout as `Unknown`; implement status re-query and callback-processing commands with retry backoff.
  - **Evidence:** Adapter clients use a configurable 10-second timeout. Timeout records become `Unknown`, persist three status-only retry commands at 1/5/15 minutes, and are executed through the Admin retry endpoint. The implementation never resubmits a payment or refunds an unresolved `Unknown`. Commit: `f5a57ce`.

- [x] **ZE-09 — Module-isolation tests**
  - Complete ArchitectureTests for forbidden internal and reverse module dependencies.
  - **Evidence:** `BuildingBlocksDependencyTests` verifies forbidden cross-module Application dependencies and ensures provider adapters remain owned by BillerIntegration. Commit: `bfe94b6`.

- [x] **ZE-10 — ElectroCo v2 change request**
  - Start only after ElectroCo v1 is merged and passing. Implement the renamed fields, integer piasters, and HMAC-SHA256 request signing on a dedicated branch.
  - **Evidence:** `ElectroCoV2Adapter` isolates renamed JSON fields, integer piasters, and HMAC-SHA256 signing behind the existing adapter seam. The v2 behavior is unit-tested in `1722314`; implementation commit is `cece575`. The v2 commit modifies only `BillerIntegration/Infrastructure/Adapters`.

- [x] **ZE-11 — ADRs, pattern dossiers, and prompt log**
  - Expand ADR-001; create ADR-004 for data ownership; complete Adapter/Factory and Command dossiers; add at least 2 prompt-log entries.
  - **Evidence:** ADR-001 includes a Phase 2 option matrix; ADR-004 documents module data ownership; `adapter-factory.md` and `command.md` contain all five dossier sections; prompt-log entries #21/#22 document corrected designs. Commit: `da28dd3`.

## Handoffs and Dependencies

- **Provides first:** BuildingBlocks interfaces and initial migration work unblock Mohab and Sayed.
- **Coordinates with:** Youssef on mock biller contracts and ElectroCo v2; Sayed on callback/reconciliation test scenarios.
- **Isolation rule:** Do not include unrelated module changes in the ElectroCo v2 branch.
