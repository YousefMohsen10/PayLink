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
| ZE-07 | Zeyad | Deliver ElectroCo v1, AquaCo SOAP/XML, and TopUpNet adapters/callback processing, including HC-2, HC-3, and HC-6 behavior. | DONE |
| ZE-08 | Zeyad | Deliver 10-second timeout, Unknown-status query/retry commands, and deduplication behavior; tests pass. | DONE |
| ZE-09 | Zeyad | Complete full module-isolation ArchitectureTests, including HC-8 boundary verification. | DONE |
| ZE-10 | Zeyad | After v1 is merged and passing, deliver the isolated ElectroCo v2 change request and exact diff proof. | DONE |
| ZE-11 | Zeyad | Expand ADR-001, add ADR-004 data ownership, complete Adapter/Factory/Command dossiers, and add at least 2 prompt-log entries (at least 2 Rejected/Fixed). | DONE |
| YO-01 | Youssef | Add `.env.example` and complete Compose wiring for the required application and infrastructure services. | DONE |
| YO-02 | Youssef | Deliver controllable ElectroCo v1, AquaCo SOAP/XML, TopUpNet async, and Mock SMS services with Docker support and required fault toggles. | DONE |
| YO-03 | Youssef | Add ElectroCo v2 mock routes, renamed fields, piasters, HMAC verification, and the 12-second/outage test toggles. | DONE |
| YO-04 | Youssef | Wire API host composition, module registration, auth/RBAC and error handling; expose at least 20 working OpenAPI endpoints. | DONE |
| YO-05 | Youssef | Apply development startup migration/seed behavior and make `/api/health` check required live dependencies. | DONE |
| YO-06 | Youssef | Deliver thin React UI for auth, wallet, bill payment, support/reconciliation, and admin demo flows. | DONE |
| YO-07 | Youssef | Add RabbitMQ to Compose; verify the API's authenticated AMQP connection and active Notifications/Reconciliation consumers through CI. | DONE |
| YO-08 | Youssef | Deliver tested local deploy and rollback scripts that preserve/restore the previous image and verify health. | DONE |
| YO-09 | Youssef | Update README to a clean-clone, two-command startup; write deployment comparison; add at least 2 prompt-log entries (at least 1 Rejected/Fixed). | DONE |
| SA-01 | Sayed | Deliver Stage 2 in-process Observer notifications, templates, attempt logging, and 3-retry-to-Undelivered behavior, including TDD Feature #4 / HC-5. | DONE |
| SA-02 | Sayed | Deliver settlement ingestion, reconciliation, discrepancy reporting/HC-7, and Daily Totals. | DONE |
| SA-03 | Sayed | Deliver immutable audit logging for money movements/admin actions and audit-log endpoint. | DONE |
| SA-04 | Sayed | Evolve Notifications and Reconciliation to RabbitMQ consumers with idempotent handling and dead-letter visibility. | DONE |
| SA-05 | Sayed | Upgrade CI for format/lint, build, tests, Docker builds, and a verified domain-line coverage gate of at least 70%. | DONE |
| SA-06 | Sayed | Wire main-branch local auto-deploy and health verification into CI; document rollback on failure. | DONE |
| SA-07 | Sayed | Add and pass deterministic integration tests for HC-1 through HC-8, coordinating implementation with module owners. | DONE |
| SA-08 | Sayed | Deliver a 100-TPS, 60-second load test and biller-outage resilience test with recorded metrics. | IN PROGRESS |
| SA-09 | Sayed | Complete Observer dossier, expand ADR-003, and add at least 2 prompt-log entries (at least 1 Rejected/Fixed). | DONE |
| SA-10 | Sayed | Record the required 8-minute demo and complete final release/tag checks after all release gates pass. | TODO |

### Dependency and Release Gates

- **Stage 1 → Stage 2:** ZE-01 and the initial database migration work are available; YO-01/YO-02 provide the required running mocks. Confirm the shared contracts and mocks before integrating modules.
- **Stage 2 → Stage 3:** The working monolith completes the full payment flow against ElectroCo v1, AquaCo, and TopUpNet, and all four TDD chains are merged. Do not start RabbitMQ evolution or the isolated v2 change before this gate.
- **ElectroCo v2:** ZE-10 starts only after ElectroCo v1 passes. Keep the change isolated and record `git diff --name-only` evidence.
- **Final release:** Verify all 8 modules, at least 20 API endpoints, coverage, all 8 hard cases, load/outage tests, RabbitMQ consumers, deployment/health/rollback, final report, prompt log, demo, and final tag.

## Progress Log

| Date | Member | Task ID(s) | Update / evidence |
|---|---|---|---|
| 2026-12-21 | Mohab | SA-07, MO-10 | Completed pre-grading readiness audit on `chore/ta-readiness-audit`: wired missing `BillerIntegration` ElectroCo v2 & TopUpNet callback secrets in `docker-compose.yml`, eliminated per-request `HttpClient` socket exhaustion via pooled singleton `SocketsHttpHandler` adapters, added `.AsNoTracking()` hot-path reads, added `AllHardCasesIntegrationTests.cs` (completing 8/8 Hard Cases HC-1..HC-8 directly in `tests/IntegrationTests/`), added `AccountsWalletDomainCoverageTests.cs` (lifting `AccountsWallet.Domain` from 67.34% to 94.97% and aggregate domain coverage to 87.92% with all 8/8 domain assemblies >80%), added `AllModulesMigrationVerificationTests.cs` (verifying all 8 DbContexts), expanded `ArchitectureTests` to 179/179 (all 168 cross-module isolation pairs + all 8 `.Domain` purity checks), and refreshed the 15-page Final Report PDF. All 328/328 solution tests, `dotnet format --verify-no-changes`, 4 mock-biller Release builds, and 70% coverage gate pass. |
| 2026-12-19 | Sayed | SA-08 | Added k6 payment and outage checks, automated funded/verified account provisioning, and the ElectroCo repeat-payment mock mode. Outage assertions passed; the 60-second 100-TPS run achieved 77.41 TPS (4,792 completed, 1,209 dropped, p95 7,910 ms, 0.13% HTTP failures), so NFR-2 remains open. Evidence: [`load-test-results-2026-12-19.md`](docs/load-test-results-2026-12-19.md), raw k6 artifacts under `artifacts/load-test/`. |
| 2026-12-18 | Sayed | SA-06 | Added the `Deploy full stack locally` CI job for pushes to `main` and the repository default branch (`develop`), which runs `deploy/deploy-local.ps1`, verifies all ten Compose services, `/api/health`, the website root, and the site `/api` proxy, and supports a persistent self-hosted runner through the `LOCAL_DEPLOY_RUNNER` repository variable. Added `deploy/watch-and-deploy.sh` and `deploy/install-local-watcher.sh` so a team laptop can poll `origin/develop` and redeploy automatically. Documented deploy, health-check, watcher, and rollback procedures in `docs/local-deployment.md` and linked them from `README.md`. The existing Compose smoke job now skips those deployment branches so the stack is left running there. |
| 2026-12-18 | Zeyad | ZE-07, ZE-08, ZE-09, ZE-10, ZE-11 | Completed BillerIntegration delivery on `codex/zeyad-biller-delivery`: REST ElectroCo, SOAP AquaCo, async TopUpNet adapters, signed/idempotent callback log, timeout `Unknown` persistence and 1/5/15-minute status retries, module isolation tests, and isolated ElectroCo v2 piaster/HMAC adapter. Evidence commits: `742f2ca`, `f68558e`, `bfe94b6`, `cece575`, `1722314`, `369cd9a`, and `da28dd3`. API build and UnitTests project build passed after merging current `develop`; vulnerable dependency warnings remain tracked outside this task. |
| 2026-12-17 | Zeyad | ZE-04, ZE-06 | Completed AccountsWallet and BillerCatalog behavior. Wallet balances are ledger-derived and concurrent holds use SQL Server `Serializable` plus `UPDLOCK, ROWLOCK`; the required non-squashed `[RED]`/`[GREEN]`/`[REFACTOR]` commits are `258c96e`, `f2121b3`, and `a5a0be6`. Added auth/wallet APIs, BCrypt, JWT role claims, Admin verification, wallet summary/ledger, and card/agent top-ups. Added active biller discovery, `IBillerCatalog` validation, and Admin biller/service CRUD and enable/disable endpoints in `ea733cb`, `5bde294`, and `c41bfce`. `dotnet build src/Backend/PayLink.Api/PayLink.Api.csproj --no-restore` passed; targeted test execution was not recorded as passed because the runner did not return a final summary. |
| 2026-12-17 | Zeyad | ZE-01, ZE-02 | Completed `BuildingBlocks` integration events (`PaymentCompletedIntegrationEvent`, `PaymentFailedRefundedIntegrationEvent`), `Africa/Cairo` business-day bounds on `IDateTimeProvider`, backward-compatible `IWalletOperations` commission/capture overloads, ERD alignment migrations (`AlignAccountsWalletWithErd`, `AlignBillerCatalogWithErd`), new `BillerIntegrationDbContext` + `InitialBillerIntegration` migration (11 normalized tables total across owned modules), and idempotent `AccountsWalletSeeder`/`BillerCatalogSeeder`. Verified `PayLink.ArchitectureTests` (`2/2`) and `PayLink.UnitTests` (`11/11`) passing. |
| 2026-12-16 | Zeyad | ZE-01 | Carried forward from the existing repository snapshot: shared BuildingBlocks interfaces and the base dependency-boundary test are present. |
| 2026-12-16 | Zeyad | ZE-02, ZE-03, ZE-05 | Carried forward from the existing repository snapshot: initial AccountsWallet and BillerCatalog persistence models/configuration/migrations exist; the full database scope remains in progress. |
| 2026-12-16 | Team | — | Created the global task register and member checklists from the Phase 2 execution playbook. Future progress must be recorded here and in the matching member checklist. |
| 2026-12-17 | Sayed | SA-01 | Started Notifications Observer and HC-5 work on `feature/sayed-sa-01`; beginning with failing tests. |
| 2026-12-17 | Sayed | SA-01 | Added notification delivery attempt tracking and bounded retry state; UnitTests pass (11/11). TDD commits: `181ee37` [RED], `5294e50` [GREEN], `4413f17` [REFACTOR]. Observer/event templates, persistence, and HC-5 integration remain in progress. |
| 2026-12-17 | Sayed | SA-01 | Completed the in-process payment Observer, completion/refund templates, HTTP gateway adapter, EF Core notification/attempt tables and migration, and HC-5 coverage. `dotnet test PayLink.sln --no-restore -m:1` passed: 17 unit, 2 integration, and 2 architecture tests. TDD evidence: `05c896a` [RED], `57d2a53` [GREEN], `04b38e2` [RED], `5757bd6` [GREEN], `3a04708` [REFACTOR]. |
| 2026-12-17 | Sayed | SA-02 | Implemented settlement CSV/JSON ingestion, exact-decimal matching, discrepancy and Daily Totals reporting, SQL report persistence, API routes, and a composition-root adapter that delegates eligible `Unknown` resolution to PaymentProcessing after three status re-queries. Evidence: 20 UnitTests and 2 ArchitectureTests passed, including HC-7 terminal-state preservation and wallet hold resolution through the payment orchestrator. |
| 2026-12-18 | Sayed | SA-04 | Implemented the RabbitMQ publisher, separate Notifications and Reconciliation consumers/queues in Compose, bounded retry and dead-letter handling, notification event/channel deduplication with pending-delivery resume, and an idempotent Reconciliation outcome projection with migrations. `dotnet build src/Backend/PayLink.Api/PayLink.Api.csproj --no-restore -m:1` passed and `docker compose config --quiet` passed with a local sample SQL password. Acceptance tests and live broker verification remain; the transactional outbox is documented as follow-up reliability work. |
| 2026-12-18 | Youssef | YO-07 | Started a focused follow-up from current `develop`: normalized `.env.example` to the exact `RABBITMQ_USER`, `RABBITMQ_PASSWORD`, and `RABBITMQ_VHOST` variables consumed by Compose, and extended the Compose smoke check to assert that both `notifications-consumer` and `reconciliation-consumer` stay running. |
| 2026-12-18 | Youssef | YO-04, YO-06, YO-07 | CI run [50324720831](https://github.com/YousefMohsen10/PayLink/actions/runs/50324720831) passed all five jobs. Backend formatting/build/tests/70% coverage gate, Mock Billers Integration, Frontend lint/build, Docker image builds, and Compose startup/deploy/rollback all passed. Compose smoke verified all ten services running, RabbitMQ Healthy, API dependency health Healthy, and OpenAPI with 40 operations, JWT Bearer, and Idempotency-Key. Marked YO-04 and YO-06 DONE as agreed. YO-07 remains IN PROGRESS because the smoke test starts both consumers but does not assert an actual consumer connection or message consumption. The preceding fix in commit `8735903` restricts development seed execution to the API instance to prevent API/consumer seed races. |
| 2026-12-18 | Youssef | YO-07 | Completed authenticated RabbitMQ verification in commit [`98f491b`](https://github.com/YousefMohsen10/PayLink/commit/98f491b06b2a354426e7d406de4074087b985665): `/api/health` opens an authenticated AMQP connection, and CI checks RabbitMQ's management API for active consumers on `paylink.notifications` and `paylink.reconciliation`. CI run [50326852729](https://github.com/YousefMohsen10/PayLink/actions/runs/50326852729) passed all five jobs; Compose startup, live dependency health, OpenAPI/authentication smoke tests, and deploy/rollback all succeeded. This confirms broker connectivity and consumer registration, not an end-to-end message roundtrip. YO-07 is now DONE on this branch. |
| 2026-12-18 | Mohab | MO-01..MO-10 | Delivered all core modules (`FeesCommissions` Strategy + TDD #3, `FraudChecks` Chain of Responsibility, `PaymentProcessing` State + TDD #2 + HC-1), 9 REST endpoints, 3 pattern dossiers (`docs/patterns/`), expanded `ADR-002`, `docs/quality-analysis.md`, Phase 2 prompt-log entries #16–#18, and 15-page Final Report PDF (PR #18), plus EF Core migrations, default §2.6 seeders, and API startup `MigrateAsync()` wiring for all 3 DbContexts (PR #23, commit `39cd0d5`). |
| 2026-12-18 | Youssef | YO-01 | Completed Compose foundation. CI run [50289750639](https://github.com/YousefMohsen10/PayLink/actions/runs/50289750639) passed `docker compose config --quiet`, backend/frontend image builds, full-stack startup of all eight services, `/api/health` dependency-health verification (`Healthy`), deploy/rollback scripts, and cleanup. `.env.example` uses local-only placeholder credentials. |
| 2026-12-18 | Youssef | YO-02 | Completed ElectroCo v1, AquaCo SOAP/XML, TopUpNet callbacks, and SMS gateway fault controls; CI run 50280559727 passed all four jobs. |
| 2026-12-18 | Youssef | YO-03 | Completed ElectroCo v2 integer-piaster routes, raw-body HMAC verification, scoped delay/outage controls, and integration tests; CI run 50046801804 passed all four jobs. |
| 2026-12-18 | Youssef | YO-04 | Completed API host composition and OpenAPI acceptance. CI run [50310460732](https://github.com/YousefMohsen10/PayLink/actions/runs/50310460732) passed backend build/tests, all five workflow jobs, full Compose startup, OpenAPI verification (at least 20 operations, JWT Bearer, Idempotency-Key), and authentication smoke test. |
| 2026-12-18 | Youssef | YO-05 | Completed startup and health behavior. Development startup applies all eight module migrations and idempotently seeds default data. `/api/health` reports bounded SQL Server connectivity and authenticated RabbitMQ AMQP reachability independently and returns 503 if either fails. CI run [50289750639](https://github.com/YousefMohsen10/PayLink/actions/runs/50289750639) started all Compose services, verified API health as `Healthy`, and exercised deploy/rollback health checks. |
| 2026-12-18 | Youssef | YO-06 | Added responsive API console for auth, wallet, billers, payments, support, reconciliation, and admin, with support for absolute API request URLs (`beb341a`); frontend lint/build and Compose smoke checks passed. |
| 2026-12-18 | Youssef | YO-08 | Completed and verified local deployment/rollback. CI run [50289750639](https://github.com/YousefMohsen10/PayLink/actions/runs/50289750639), job `Compose startup and deploy rollback`, successfully exercised both scripts: deploy completed with API health passing; rollback restored the saved image snapshot, recreated the stack without rebuilding, and passed API health. Final `/api/health` response reported SQL Server and RabbitMQ as Healthy. |
| 2026-12-18 | Youssef | YO-09 | Completed documentation deliverables. `README.md` gives exactly two clean-clone startup commands; CI run [50289750639](https://github.com/YousefMohsen10/PayLink/actions/runs/50289750639) used a clean checkout, copied `.env.example`, built and started all eight Compose services, and verified live API dependency health. `docs/deployment-comparison.md` compares local Compose, cloud VM, and managed containers across cost, scaling, and risks (434 words). `docs/prompt-log.md` contains five Youssef Phase 2 entries, all with documented `Fixed` verdicts. |

## Repository Snapshot and Current Scope

The following snapshot describes the current consolidated `feature/phase2-integration` branch as of 2026-12-18.

### Git and Shared Infrastructure

- The previous snapshot recorded `develop` at `7d4e9f0`, with the Phase 1 documentation and BuildingBlocks/data-access work merged there.
- `.env.example` includes local-only values for SQL Server, JWT, RabbitMQ, and all mock services; `.env` and deployment snapshots are gitignored.
- `docker-compose.yml` wires SQL Server, API, frontend, RabbitMQ, ElectroCo, AquaCo, TopUpNet, and SmsGateway. CI run 50289750639 validated Compose, built the application images, started all eight services, verified API dependency health, and completed deployment/rollback and cleanup.
- `mock-billers/` contains four runnable .NET 10 services, Dockerfiles, fault controls, and Python integration tests. CI confirmed the four projects build; the ElectroCo latency test was stabilized with a warm-up request.
- API host includes all eight module registrations, JWT bearer auth, Problem Details, OpenAPI bearer scheme (40 operations), and mapped Auth/Wallet/Billers/Callbacks/Reconciliation/Payments/Support/Fees/Fraud/Audit endpoints. Fees/Fraud/Payments services, EF Core migrations, and default seeders are registered, and BillerIntegration registers the ElectroCo (v1/v2), AquaCo, and TopUpNet adapters through `IBillerGateway`.
- Development startup migrates all eight module DbContexts and idempotently seeds AccountsWallet, BillerCatalog, FeesCommissions, and FraudChecks; `/api/health` performs bounded live SQL Server and authenticated RabbitMQ AMQP connectivity checks.
- The React frontend is a responsive API console; lint/build passed. End-to-end bill payment remains dependent on the provider adapter and Fees/Fraud schema migrations.
- `deploy/` contains PowerShell deploy/rollback scripts. CI run 50289750639 exercised deployment and rollback end-to-end and verified `/api/health` afterward.
- README, deployment comparison, and Phase 2 prompt-log entries are present. Fresh-clone verification is pending.

### Module Snapshot

| Module | Owner | Carried-forward state |
|---|---|---|
| AccountsWallet | Zeyad | Persistence, auth, wallet operations/endpoints, ledger concurrency handling, and TDD Feature #1 are complete. |
| BillerCatalog | Zeyad | Persistence, catalog validation, customer discovery, and Admin CRUD/status endpoints are complete. |
| BillerIntegration | Zeyad | REST/SOAP/async adapters, signed TopUpNet callbacks, durable 1/5/15-minute status retries, provider isolation tests, and isolated ElectroCo v2 adapter are complete on `codex/zeyad-biller-delivery`. |
| PaymentProcessing | Mohab | Complete: 8-state/9-transition State pattern, 9-step orchestrator, SHA-256 HC-1 idempotency, Support timeline, FR-27 RefundRequest, EF Core migration, endpoints, and TDD #2 merged (PR #18 & PR #23). |
| FeesCommissions | Mohab | Complete: Strategy + Promotion decorator, 40% agent commission, EF Core migration, default §2.6 seeder, admin endpoint, and TDD #3 merged (PR #18 & PR #23). |
| FraudChecks | Mohab | Complete: Chain of Responsibility, Cairo daily limits, 60s velocity 10-min block, EF Core migration, default §2.6 seeder, and admin/support endpoints merged (PR #18 & PR #23). |
| Notifications | Sayed | In-process Observer, provider adapter, RabbitMQ publisher/consumer evolution, and persistence are integrated; acceptance tests and live broker verification remain. |
| Reconciliation | Sayed | Settlement ingestion/reporting, payment gateway adapter, and RabbitMQ outcome projection are integrated; acceptance tests and live broker verification remain. |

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
