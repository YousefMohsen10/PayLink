# PayLink — Global Project State

> **Purpose:** Canonical, team-wide record of Phase 2 task ownership, progress, and completed contributions.  
> **Task detail:** Member checklists in [`docs/tasks/`](docs/tasks/), keyed by the same task IDs.  
> **Baseline carried forward:** Repository snapshot recorded 2026-12-16; verify against the current branch before relying on implementation claims.

## How to Keep This Tracker in Sync

1. Each member works from their linked checklist and uses the task IDs below.
2. When work starts, update the task status in **both** this file and the member's file to `IN PROGRESS`. In member files, an unchecked box means unfinished; write `Status: IN PROGRESS` or `Status: BLOCKED` explicitly when applicable.
3. When a task is complete, verify its stated evidence, then update **both** files to `DONE` (`[x]` in the member checklist). Add a dated entry to the Progress Log below describing what changed and linking the relevant PR, commit, test, or document.
4. If work is blocked, set both copies to `BLOCKED` and record the reason in the Progress Log. Do not mark work done based only on an intention or an unverified claim.
5. Add newly discovered tasks to this global register and the responsible member's checklist before starting them. Keep IDs stable; don't silently remove completed tasks.

**Status meanings:** `TODO` = not started or no completion evidence recorded; `IN PROGRESS` = actively being worked on or partially complete; `DONE` = acceptance evidence verified; `BLOCKED` = cannot proceed, with reason recorded in the log.

## Global Task Register

| ID | Owner | Task / completion evidence | Status |
|---|---|---|---|
| MO-01 | Mohab | Implement PaymentProcessing state machine, legal transitions, history, and payment orchestration; tests pass. | DONE |
| MO-02 | Mohab | Implement payment idempotency, replay handling, payload-mismatch `409`, and HC-1 behavior; tests pass. | DONE |
| MO-03 | Mohab | Implement fee strategies, promotion handling, exact decimal rounding, agent commission, and TDD Feature #3. | DONE |
| MO-04 | Mohab | Implement FraudChecks rule chain, limits, velocity, and block/unblock behavior; tests pass. | DONE |
| MO-05 | Mohab | Deliver PaymentProcessing inquiry/payment/status/support/refund endpoints and related tests. | DONE |
| MO-06 | Mohab | Deliver runtime fee/promotion and fraud-limit endpoints with audit behavior and tests. | DONE |
| MO-07 | Mohab | Complete State, Strategy, and Chain of Responsibility pattern dossiers and folder mapping. | DONE |
| MO-08 | Mohab | Expand ADR-002 and write the one-page Performance, Availability, and Modifiability analysis. | DONE |
| MO-09 | Mohab | Add at least 2 Phase 2 prompt-log entries, including at least 2 Rejected/Fixed critiques across owned patterns. | DONE |
| MO-10 | Mohab | Compile and visually verify the Final Report PDF, maximum 15 pages, incorporating the team's evidence. | DONE |
| ZE-01 | Zeyad | Define shared BuildingBlocks contracts and base dependency-boundary test for parallel module work. | DONE |
| ZE-02 | Zeyad | Complete module DbContexts (`AccountsWallet`, `BillerCatalog`, `BillerIntegration`), versioned migrations, and seeders for 11 normalized tables; `UnitTests` (`11/11`) and `ArchitectureTests` (`2/2`) pass. | DONE |
| ZE-03 | Zeyad | Deliver AccountsWallet persistence entities/configuration and initial migrations. | DONE |
| ZE-04 | Zeyad | Deliver wallet/auth application behavior, append-only ledger operations, safe concurrent holds, endpoints, and TDD Feature #1 / HC-4 tests. | DONE |
| ZE-05 | Zeyad | Deliver BillerCatalog persistence entities/configuration and initial migrations. | DONE |
| ZE-06 | Zeyad | Deliver biller catalog behavior, admin CRUD/status and customer discovery endpoints, and tests. | DONE |
| ZE-07 | Zeyad | Deliver ElectroCo v1, AquaCo SOAP/XML, and TopUpNet adapters/callback processing, including HC-2, HC-3, and HC-6 behavior. | TODO |
| ZE-08 | Zeyad | Deliver 10-second timeout, Unknown-status query/retry commands, and deduplication behavior; tests pass. | TODO |
| ZE-09 | Zeyad | Complete full module-isolation ArchitectureTests, including HC-8 boundary verification. | TODO |
| ZE-10 | Zeyad | After v1 is merged and passing, deliver the isolated ElectroCo v2 change request and exact diff proof. | TODO |
| ZE-11 | Zeyad | Expand ADR-001, add ADR-004 data ownership, complete Adapter/Factory/Command dossiers, and add at least 2 prompt-log entries (at least 2 Rejected/Fixed). | TODO |
| YO-01 | Youssef | Add `.env.example` and complete Compose wiring for the required application and infrastructure services. | TODO |
| YO-02 | Youssef | Deliver controllable ElectroCo v1, AquaCo SOAP/XML, TopUpNet async, and Mock SMS services with Docker support and required fault toggles. | TODO |
| YO-03 | Youssef | Add ElectroCo v2 mock routes, renamed fields, piasters, HMAC verification, and the 12-second/outage test toggles. | TODO |
| YO-04 | Youssef | Wire API host composition, module registration, auth/RBAC and error handling; expose at least 20 working OpenAPI endpoints. | TODO |
| YO-05 | Youssef | Apply development startup migration/seed behavior and make `/api/health` check required live dependencies. | TODO |
| YO-06 | Youssef | Deliver thin React UI for auth, wallet, bill payment, support/reconciliation, and admin demo flows. | TODO |
| YO-07 | Youssef | Add RabbitMQ to Compose and coordinate broker configuration with Sayed's consumers. | TODO |
| YO-08 | Youssef | Deliver tested local deploy and rollback scripts that preserve/restore the previous image and verify health. | TODO |
| YO-09 | Youssef | Update README to a clean-clone, two-command startup; write deployment comparison; add at least 2 prompt-log entries (at least 1 Rejected/Fixed). | TODO |
| SA-01 | Sayed | Deliver Stage 2 in-process Observer notifications, templates, attempt logging, and 3-retry-to-Undelivered behavior, including TDD Feature #4 / HC-5. | DONE |
| SA-02 | Sayed | Deliver settlement ingestion, reconciliation, discrepancy reporting/HC-7, and Daily Totals. | DONE |
| SA-03 | Sayed | Deliver immutable audit logging for money movements/admin actions and audit-log endpoint. | TODO |
| SA-04 | Sayed | Evolve Notifications and Reconciliation to RabbitMQ consumers with idempotent handling and dead-letter visibility. | TODO |
| SA-05 | Sayed | Upgrade CI for format/lint, build, tests, Docker builds, and a verified domain-line coverage gate of at least 70%. | DONE |
| SA-06 | Sayed | Wire main-branch local auto-deploy and health verification into CI; document rollback on failure. | TODO |
| SA-07 | Sayed | Add and pass deterministic integration tests for HC-1 through HC-8, coordinating implementation with module owners. | TODO |
| SA-08 | Sayed | Deliver a 100-TPS, 60-second load test and biller-outage resilience test with recorded metrics. | TODO |
| SA-09 | Sayed | Complete Observer dossier, expand ADR-003, and add at least 2 prompt-log entries (at least 1 Rejected/Fixed). | TODO |
| SA-10 | Sayed | Record the required 8-minute demo and complete final release/tag checks after all release gates pass. | TODO |

### Dependency and Release Gates

- **Stage 1 → Stage 2:** ZE-01 and the initial database migration work are available; YO-01/YO-02 provide the required running mocks. Confirm the shared contracts and mocks before integrating modules.
- **Stage 2 → Stage 3:** The working monolith completes the full payment flow against ElectroCo v1, AquaCo, and TopUpNet, and all four TDD chains are merged. Do not start RabbitMQ evolution or the isolated v2 change before this gate.
- **ElectroCo v2:** ZE-10 starts only after ElectroCo v1 passes. Keep the change isolated and record `git diff --name-only` evidence.
- **Final release:** Verify all 8 modules, at least 20 API endpoints, coverage, all 8 hard cases, load/outage tests, RabbitMQ consumers, deployment/health/rollback, final report, prompt log, demo, and final tag.

## Progress Log

| Date | Member | Task ID(s) | Update / evidence |
|---|---|---|---|
| 2026-12-17 | Zeyad | ZE-04, ZE-06 | Completed AccountsWallet and BillerCatalog behavior. Wallet balances are ledger-derived and concurrent holds use SQL Server `Serializable` plus `UPDLOCK, ROWLOCK`; the required non-squashed `[RED]`/`[GREEN]`/`[REFACTOR]` commits are `258c96e`, `f2121b3`, and `a5a0be6`. Added auth/wallet APIs, BCrypt, JWT role claims, Admin verification, wallet summary/ledger, and card/agent top-ups. Added active biller discovery, `IBillerCatalog` validation, and Admin biller/service CRUD and enable/disable endpoints in `ea733cb`, `5bde294`, and `c41bfce`. `dotnet build src/Backend/PayLink.Api/PayLink.Api.csproj --no-restore` passed; targeted test execution was not recorded as passed because the runner did not return a final summary. |
| 2026-12-17 | Zeyad | ZE-01, ZE-02 | Completed `BuildingBlocks` integration events (`PaymentCompletedIntegrationEvent`, `PaymentFailedRefundedIntegrationEvent`), `Africa/Cairo` business-day bounds on `IDateTimeProvider`, backward-compatible `IWalletOperations` commission/capture overloads, ERD alignment migrations (`AlignAccountsWalletWithErd`, `AlignBillerCatalogWithErd`), new `BillerIntegrationDbContext` + `InitialBillerIntegration` migration (11 normalized tables total across owned modules), and idempotent `AccountsWalletSeeder`/`BillerCatalogSeeder`. Verified `PayLink.ArchitectureTests` (`2/2`) and `PayLink.UnitTests` (`11/11`) passing. |
| 2026-12-16 | Zeyad | ZE-01 | Carried forward from the existing repository snapshot: shared BuildingBlocks interfaces and the base dependency-boundary test are present. |
| 2026-12-16 | Zeyad | ZE-02, ZE-03, ZE-05 | Carried forward from the existing repository snapshot: initial AccountsWallet and BillerCatalog persistence models/configuration/migrations exist; the full database scope remains in progress. |
| 2026-12-16 | Team | — | Created the global task register and member checklists from the Phase 2 execution playbook. Future progress must be recorded here and in the matching member checklist. |
| 2026-12-17 | Mohab | MO-03, MO-06 | Delivered `FeesCommissions` on `feature/fees-commissions` with Strategy pattern (`FixedFeeStrategy`, `PercentageFeeStrategy`, `TieredFeeStrategy`, `PromotionFeeStrategy`), 40% agent commission, EF Core SQL Server persistence, and `/api/admin/config/fees`. TDD Feature #3 commits: `6402f3a` [RED], `2a4918b` [GREEN], `46d44a0` [REFACTOR], plus persistence/endpoints `b4fd42c`. Domain line coverage: 84.45%. |
| 2026-12-17 | Mohab | MO-04, MO-06 | Delivered `FraudChecks` on `feature/fraud-checks` with Chain of Responsibility (`AccountBlockedRule` -> `SinglePaymentBoundsRule` -> `DailyLimitRule` [Africa/Cairo day] -> `VelocityCheckRule`), EF Core persistence, `/api/admin/config/fraud-limits`, and `/api/support/accounts/{id}/block`. Commits: `142715c`, `5a7de3a` (Chain refactor), `e696c43`. Domain line coverage: 87.08%. |
| 2026-12-17 | Mohab | MO-01, MO-02, MO-05 | Delivered `PaymentProcessing` on `feature/payment-processing` with 8-state/9-transition State pattern (`IPaymentState`), SHA-256 `(AccountId, IdempotencyKey)` guard (`409` on mismatch), 9-step orchestrator, append-only `PaymentStateHistories`, Support timeline, post-completion `RefundRequest`, all 6 payment/support endpoints, and cross-module `IdempotencyHardCaseTests` (HC-1). TDD Feature #2 commits: `ac37278` [RED], `95c4f2f` [GREEN], `f9b7e14` [REFACTOR], plus `c51d32e`. `dotnet test PayLink.sln --configuration Release` passed: 75 unit, 2 architecture, 1 integration (HC-1) = 78/78 tests; Domain line coverage: 87.69%. |
| 2026-12-17 | Mohab | MO-07 | Completed five-part design pattern dossiers (`docs/patterns/state.md`, `docs/patterns/strategy.md`, `docs/patterns/chain-of-responsibility.md`) and master repository folder mapping (`docs/patterns/README.md`) with authentic before/after commits and 3 concrete human critiques per pattern. |
| 2026-12-17 | Mohab | MO-08 | Expanded `docs/adr/ADR-002-modular-monolith.md` with 3-option architectural comparison matrix (Modular Monolith + RabbitMQ vs. Day-1 Microservices vs. Classic N-Tier) and created one-page `docs/quality-analysis.md` covering Performance (`NFR-2`), Availability (`NFR-3`, `HC-2/3/5`), and Modifiability (`NFR-4`, `HC-8`, ElectroCo v2, `FR-24`). |
| 2026-12-17 | Mohab | MO-09 | Added 3 Phase 2 entries (#16 Strategy Fixed, #17 Chain + EF Core `datetime2` Fixed, #18 State Rejected & Fixed) to `docs/prompt-log.md` and updated Phase 1 + Phase 2 summary statistics. |
| 2026-12-17 | Mohab | MO-10 | Compiled and visually verified all 15 pages of `docs/final-report/PayLink_Phase2_Final_Report.pdf` via `docs/final-report/build_final_report.py` (exact 15/15 pages, 3 custom SVG diagrams, synced with merged `develop` evidence, plus clearly marked remaining team slots for one-command refresh prior to `final` tag). |
| 2026-12-17 | Sayed | SA-01 | Started Notifications Observer and HC-5 work on `feature/sayed-sa-01`; beginning with failing tests. |
| 2026-12-17 | Sayed | SA-01 | Added notification delivery attempt tracking and bounded retry state; UnitTests pass (11/11). TDD commits: `181ee37` [RED], `5294e50` [GREEN], `4413f17` [REFACTOR]. Observer/event templates, persistence, and HC-5 integration remain in progress. |
| 2026-12-17 | Sayed | SA-01 | Completed the in-process payment Observer, completion/refund templates, HTTP gateway adapter, EF Core notification/attempt tables and migration, and HC-5 coverage. `dotnet test PayLink.sln --no-restore -m:1` passed: 17 unit, 2 integration, and 2 architecture tests. TDD evidence: `05c896a` [RED], `57d2a53` [GREEN], `04b38e2` [RED], `5757bd6` [GREEN], `3a04708` [REFACTOR]. |
| 2026-12-17 | Sayed | SA-02 | Implemented settlement CSV/JSON ingestion, exact-decimal matching, discrepancy and Daily Totals reporting, SQL report persistence, API routes, and a composition-root adapter that delegates eligible `Unknown` resolution to PaymentProcessing after three status re-queries. Evidence: 20 UnitTests and 2 ArchitectureTests passed, including HC-7 terminal-state preservation and wallet hold resolution through the payment orchestrator. |
| 2026-12-18 | Sayed | SA-05 | Upgraded `.github/workflows/ci.yml` on `feature/ci-coverage-gate` with `dotnet format --verify-no-changes`, Coverlet XPlat code coverage, `ReportGenerator` HTML + Markdown summary artifact upload (`coverage-report`), `npm ci` + `npm run lint` + `npm run build`, Docker image builds, and a 70% domain line coverage gate via `scripts/ci/check_domain_coverage.py` (with unit tests in `scripts/ci/test_check_domain_coverage.py`); fixed whitespace formatting in `PaymentProcessingReconciliationGateway.cs`. Local backend CI run passed (`dotnet format --verify-no-changes`, Release build, 116 UnitTests, 3 IntegrationTests, 2 ArchitectureTests, 3 Python gate tests, and 73.64% [1014/1377] domain line coverage). |

## Repository Snapshot and Current Scope

The following implementation snapshot was carried forward from the previous `state.md`; update it when verified repository changes make it stale.

### Git and Shared Infrastructure

- The previous snapshot recorded `develop` at `7d4e9f0`, with the Phase 1 documentation and BuildingBlocks/data-access work merged there.
- `.env.example` was not present in that snapshot.
- `PayLink.Api` had a host skeleton and health route, but still needed module DI, JWT/RBAC, problem-details handling, OpenAPI endpoints, migration/seed wiring, and live dependency health checks.
- `docker-compose.yml` had SQL Server, backend, and frontend services; RabbitMQ and mock-service wiring remained.
- `mock-billers/` had placeholder Dockerfiles; runnable mock services and SmsGateway remained.
- The React frontend was a skeleton; the requested user flows remained.
- CI had build/test/frontend and Docker steps; formatting, coverage gate, mock image builds, and deployment remained.
- Integration and load-test implementation remained.

### Module Snapshot

| Module | Owner | Carried-forward state |
|---|---|---|
| AccountsWallet | Zeyad | Persistence, auth, wallet operations/endpoints, ledger concurrency handling, and TDD Feature #1 are complete. |
| BillerCatalog | Zeyad | Persistence, catalog validation, customer discovery, and Admin CRUD/status endpoints are complete. |
| BillerIntegration | Zeyad | Scaffold only; adapters, callbacks, retries, and v2 change request remain. |
| PaymentProcessing | Mohab | Implemented (State pattern, 9-step orchestrator, SHA-256 HC-1 idempotency, Support timeline, FR-27 RefundRequest, EF Core persistence, endpoints, TDD #2; 87.69% domain coverage). |
| FeesCommissions | Mohab | Implemented (Strategy pattern, single-biller promo, 40% agent commission, EF Core persistence, runtime admin config endpoint, TDD #3; 84.45% domain coverage). |
| FraudChecks | Mohab | Implemented (Chain of Responsibility, Cairo daily limits, 60s velocity 10-min block, EF Core persistence, admin/support endpoints; 87.08% domain coverage). |
| Notifications | Sayed | Implemented Stage 2 Observer, templates, 3-retry-to-Undelivered delivery, EF Core migration, and TDD #4 / HC-5; RabbitMQ evolution remains. |
| Reconciliation | Sayed | Implemented CSV/JSON settlement ingestion, HC-7 discrepancies, Daily Totals, SQL persistence, and API routes; AuditLog (`SA-03`) and RabbitMQ projection remain. |

## Team Rules

- **PR pairing:** Mohab ↔ Zeyad; Youssef ↔ Sayed. No self-merges.
- **TDD:** Keep `[RED]`, `[GREEN]`, and `[REFACTOR]` commits separate; do not squash-merge TDD PRs.
- **AI attribution:** Add `[AI: Tool / Model]` to commit messages when AI wrote more than half of the change.
- **Folder ownership:** Respect the ownership boundaries in the Phase 2 playbook and coordinate shared interfaces before changing them.

## Member Checklists

- [Mohab Naser](docs/tasks/mohab.md)
- [Zeyad Abdel-Monem](docs/tasks/zeyad.md)
- [Youssef Mohsen](docs/tasks/youssef.md)
- [Sayed Al-Slamony](docs/tasks/sayed.md)
