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
| MO-01 | Mohab | Implement PaymentProcessing state machine, legal transitions, history, and payment orchestration; tests pass. | TODO |
| MO-02 | Mohab | Implement payment idempotency, replay handling, payload-mismatch `409`, and HC-1 behavior; tests pass. | TODO |
| MO-03 | Mohab | Implement fee strategies, promotion handling, exact decimal rounding, agent commission, and TDD Feature #3. | TODO |
| MO-04 | Mohab | Implement FraudChecks rule chain, limits, velocity, and block/unblock behavior; tests pass. | TODO |
| MO-05 | Mohab | Deliver PaymentProcessing inquiry/payment/status/support/refund endpoints and related tests. | TODO |
| MO-06 | Mohab | Deliver runtime fee/promotion and fraud-limit endpoints with audit behavior and tests. | TODO |
| MO-07 | Mohab | Complete State, Strategy, and Chain of Responsibility pattern dossiers and folder mapping. | TODO |
| MO-08 | Mohab | Expand ADR-002 and write the one-page Performance, Availability, and Modifiability analysis. | TODO |
| MO-09 | Mohab | Add at least 2 Phase 2 prompt-log entries, including at least 2 Rejected/Fixed critiques across owned patterns. | TODO |
| MO-10 | Mohab | Compile and visually verify the Final Report PDF, maximum 15 pages, incorporating the team's evidence. | TODO |
| ZE-01 | Zeyad | Define shared BuildingBlocks contracts and base dependency-boundary test for parallel module work. | DONE |
| ZE-02 | Zeyad | Complete SQL Server DbContext, versioned migrations, and seed data for at least 10 normalized tables. | IN PROGRESS |
| ZE-03 | Zeyad | Deliver AccountsWallet persistence entities/configuration and initial migrations. | DONE |
| ZE-04 | Zeyad | Deliver wallet/auth application behavior, append-only ledger operations, safe concurrent holds, endpoints, and TDD Feature #1 / HC-4 tests. | TODO |
| ZE-05 | Zeyad | Deliver BillerCatalog persistence entities/configuration and initial migrations. | DONE |
| ZE-06 | Zeyad | Deliver biller catalog behavior, admin CRUD/status and customer discovery endpoints, and tests. | TODO |
| ZE-07 | Zeyad | Deliver ElectroCo v1, AquaCo SOAP/XML, and TopUpNet adapters/callback processing, including HC-2, HC-3, and HC-6 behavior. | TODO |
| ZE-08 | Zeyad | Deliver 10-second timeout, Unknown-status query/retry commands, and deduplication behavior; tests pass. | TODO |
| ZE-09 | Zeyad | Complete full module-isolation ArchitectureTests, including HC-8 boundary verification. | TODO |
| ZE-10 | Zeyad | After v1 is merged and passing, deliver the isolated ElectroCo v2 change request and exact diff proof. | TODO |
| ZE-11 | Zeyad | Expand ADR-001, add ADR-004 data ownership, complete Adapter/Factory/Command dossiers, and add at least 2 prompt-log entries (at least 2 Rejected/Fixed). | TODO |
| YO-01 | Youssef | Add `.env.example` and complete Compose wiring for the required application and infrastructure services. | IN PROGRESS |
| YO-02 | Youssef | Deliver controllable ElectroCo v1, AquaCo SOAP/XML, TopUpNet async, and Mock SMS services with Docker support and required fault toggles. | DONE |
| YO-03 | Youssef | Add ElectroCo v2 mock routes, renamed fields, piasters, HMAC verification, and the 12-second/outage test toggles. | DONE |
| YO-04 | Youssef | Wire API host composition, module registration, auth/RBAC and error handling; expose at least 20 working OpenAPI endpoints. | BLOCKED |
| YO-05 | Youssef | Apply development startup migration/seed behavior and make `/api/health` check required live dependencies. | IN PROGRESS |
| YO-06 | Youssef | Deliver thin React UI for auth, wallet, bill payment, support/reconciliation, and admin demo flows. | IN PROGRESS |
| YO-07 | Youssef | Add RabbitMQ to Compose and coordinate broker configuration with Sayed's consumers. | IN PROGRESS |
| YO-08 | Youssef | Deliver tested local deploy and rollback scripts that preserve/restore the previous image and verify health. | IN PROGRESS |
| YO-09 | Youssef | Update README to a clean-clone, two-command startup; write deployment comparison; add at least 2 prompt-log entries (at least 1 Rejected/Fixed). | IN PROGRESS |
| SA-01 | Sayed | Deliver Stage 2 in-process Observer notifications, templates, attempt logging, and 3-retry-to-Undelivered behavior, including TDD Feature #4 / HC-5. | TODO |
| SA-02 | Sayed | Deliver settlement ingestion, reconciliation, discrepancy reporting/HC-7, and Daily Totals. | TODO |
| SA-03 | Sayed | Deliver immutable audit logging for money movements/admin actions and audit-log endpoint. | TODO |
| SA-04 | Sayed | Evolve Notifications and Reconciliation to RabbitMQ consumers with idempotent handling and dead-letter visibility. | TODO |
| SA-05 | Sayed | Upgrade CI for format/lint, build, tests, Docker builds, and a verified domain-line coverage gate of at least 70%. | TODO |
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
| 2026-12-16 | Zeyad | ZE-01 | Carried forward from the existing repository snapshot: shared BuildingBlocks interfaces and the base dependency-boundary test are present. |
| 2026-12-16 | Zeyad | ZE-02, ZE-03, ZE-05 | Carried forward from the existing repository snapshot: initial AccountsWallet and BillerCatalog persistence models/configuration/migrations exist; the full database scope remains in progress. |
| 2026-12-16 | Team | — | Created the global task register and member checklists from the Phase 2 execution playbook. Future progress must be recorded here and in the matching member checklist. |
| 2026-12-17 | Youssef | YO-01 | Added SQL Server, backend, frontend, and four mock billers to Compose; added `.env.example` and Compose config validation. RabbitMQ was subsequently added on `feature/rabbitmq-compose`; full container-start verification remains. |
| 2026-12-17 | Youssef | YO-02 | Added AquaCo `BILLER_REFUSED` fault toggle and integration coverage. CI run [50051151856](https://github.com/YousefMohsen10/PayLink/actions/runs/50051151856) passed Frontend, Backend, Mock Billers Integration, and Docker images; mock fault/load/inspection acceptance checks are covered. |
| 2026-12-17 | Youssef | YO-03 | Added ElectroCo v2 routes, integer piasters, HMAC validation, scoped delay/outage toggles, and contract tests. CI run 50046801804 passed all four jobs; external provider contract approval remains a handoff, not part of mock implementation completion. |
| 2026-12-18 | Youssef | YO-08 | Added local PowerShell deployment and rollback scripts. They preserve prior application image tags, deploy with Docker Compose, and verify `/api/health`; end-to-end execution is still pending. |
| 2026-12-18 | Youssef | YO-04 | BLOCKED — Added OpenAPI document generation and Problem Details exception handling as independent host groundwork. Full module registration, JWT/RBAC, and 20 working endpoints remain blocked because the current feature branch contains scaffold-only PaymentProcessing, FeesCommissions, FraudChecks, and Notifications projects. Required implementations/endpoints exist on teammate branches but are not integrated into this branch; wait for the agreed integration baseline. |
| 2026-12-18 | Youssef | YO-05 | Added Development-mode migrations for the available AccountsWallet and BillerCatalog DbContexts and changed `/api/health` to report SQL Server and RabbitMQ health with HTTP 503 when either dependency is unhealthy. Full seed data and other module migrations remain dependent on team integration. |
| 2026-12-18 | Youssef | YO-06 | Replaced the frontend welcome screen with a responsive API console for authentication, wallet, billers, payments, support, reconciliation, and administration; added a Vite proxy. Frontend CI is being verified; end-to-end flows await API integration. |
| 2026-12-18 | Youssef | YO-07 | Added RabbitMQ management service, persistent broker volume, health check, and backend connection settings on `feature/rabbitmq-compose`. Compose CI passed; publisher/consumer integration and live container verification remain pending. |
| 2026-12-18 | Youssef | YO-09 | Updated the Phase 2 README with a two-command Compose walkthrough, service URLs, and local checks; added the local Compose/cloud VM/managed containers comparison and two Phase 2 prompt-log entries. Documentation CI passed; fresh-clone walkthrough verification remains pending. |

## Repository Snapshot and Current Scope

The following snapshot summarizes the verified work across the current Youssef feature branches. These branches are intentionally separate and have not been merged.

### Git and Shared Infrastructure

- The previous snapshot recorded `develop` at `7d4e9f0`, with the Phase 1 documentation and BuildingBlocks/data-access work merged there.
- `.env.example` contains local-only sample values for SQL Server, RabbitMQ, and the mock billers; `.env` remains gitignored.
- `feature/rabbitmq-compose` wires SQL Server, backend, frontend, RabbitMQ, and all four mock services into Compose. Compose configuration validation passes CI; full container startup still needs a local end-to-end run.
- `feature/live-dependency-health` applies the available AccountsWallet and BillerCatalog migrations in Development and checks SQL Server plus RabbitMQ readiness at `/api/health`. Seed data and migrations for the remaining modules are still pending team integration.
- `feature/thin-react-ui` replaces the welcome page with a responsive API-driven console for auth, wallet, billers, payments, support, reconciliation, and admin operations. Frontend CI is being verified; end-to-end flows await API integration.
- `deploy/` contains local deployment and rollback scripts that snapshot application images and verify `/api/health`; end-to-end execution remains pending.
- CI covers .NET build/tests, frontend lint/build, mock-biller integration tests, Compose validation, and Docker image builds. Coverage gates and full-stack deployment verification remain.
- `feature/mock-billers` has runnable ElectroCo, AquaCo, TopUpNet, and SMS mock services with contract integration tests.
- The API host now exposes an OpenAPI document and Problem Details exception handling. Module registration, JWT/RBAC, and 20 working endpoints remain blocked until the module implementations on teammate branches are integrated.

### Module Snapshot

| Module | Owner | Carried-forward state |
|---|---|---|
| AccountsWallet | Zeyad | Persistence entities/configuration/migration are present in this branch; application behavior and endpoints are maintained on the team's integration branches and are not yet integrated here. |
| BillerCatalog | Zeyad | Persistence entities/configuration/migration are present; catalog behavior/endpoints exist on `develop` but are not yet integrated into this feature branch. |
| BillerIntegration | Zeyad | Scaffold only in this feature branch; provider adapters and callback behavior remain on the owner's work branch and are not integrated here. |
| PaymentProcessing | Mohab | Scaffold only in this feature branch; the owner's implementation and endpoint contracts are available on `feature/payment-processing` but are not integrated here. |
| FeesCommissions | Mohab | Scaffold only in this feature branch; the owner's implementation is on `feature/payment-processing` and is not integrated here. |
| FraudChecks | Mohab | Scaffold only in this feature branch; the owner's implementation is on `feature/payment-processing` and is not integrated here. |
| Notifications | Sayed | Observer/provider work is on `feature/notifications-observer`; RabbitMQ publisher/consumer evolution and integration remain with the owner. |
| Reconciliation | Sayed | Reconciliation work is available on `develop`; audit and RabbitMQ projection integration remain with the owner. |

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
