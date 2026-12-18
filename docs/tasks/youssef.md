# Youssef Mohsen — Phase 2 Task Plan

> **Role:** Platform Services, Mock Billers, Thin UI & Deployment Lead  
> **Owns:** Mock services, API host integration, React UI, Compose, deploy scripts, README  
> **Global status and contribution history:** [`state.md`](../../state.md)

## Working Agreement

- Task IDs are stable references shared with the global register.
- `[x]` means the acceptance criteria are met; `[ ]` means unfinished. Add `Status: IN PROGRESS` or `Status: BLOCKED` beside a task when applicable.
- Before marking a task complete, update the matching `state.md` row and add a dated Progress Log entry with evidence.
- Keep secrets out of `.env.example`, source control, and logs. Coordinate API route implementations with module owners.

## Tasks

- [ ] **YO-01 — Environment and Compose foundation**
  - Status: IN PROGRESS — SQL Server, backend, frontend, four mock billers, and RabbitMQ are wired in separate feature branches; CI validates Compose configuration. Full container startup verification remains.
  - Add `.env.example` and wire SQL Server, backend, frontend, RabbitMQ, ElectroCo, AquaCo, TopUpNet, and SmsGateway into Compose.
  - **Done when:** `docker compose config` validates the stack, required containers start, and the example configuration contains no real credentials.

- [x] **YO-02 — Mock billers and SMS**
  - Status: DONE — HC-2 timeout, HC-3 AquaCo refusal, HC-5 SMS 503, HC-6 duplicate callback, fast mode, and SMS inspection are covered by integration tests; CI run 50051151856 passed all four jobs.
  - Build Dockerized ElectroCo v1, AquaCo SOAP/XML, TopUpNet asynchronous callback, and Mock SMS/Push services.
  - **Done when:** Fault toggles support HC-2 (12-second timeout), HC-3 (AquaCo refusal), HC-5 (SMS 503), HC-6 (duplicate callback), load-test fast mode, and SMS message inspection.

- [x] **YO-03 — ElectroCo v2 mock**
  - Status: DONE — v2 routes, integer-piaster contract, HMAC verification, fault toggles, integration tests, and CI run 50046801804 passed.
  - Add v2 routes, renamed JSON fields, integer piasters, HMAC-SHA256 verification, and delay/outage toggles.
  - **Done when:** Contract tests demonstrate valid/invalid signature handling and the v2 mock supports Zeyad's isolated change-request tests.

- [ ] **YO-04 — API host and OpenAPI**
  - Status: BLOCKED — Added the OpenAPI document endpoint and Problem Details exception handling as independent host groundwork. The current integration branch still contains scaffold-only PaymentProcessing, FeesCommissions, FraudChecks, and Notifications projects. Their implementations and endpoint contracts are on teammate branches and must be integrated before the API host can register all modules and expose 20 working endpoints. No teammate branch was modified.
  - Wire module registration, JWT/RBAC, RFC-7807 errors, and Swagger/OpenAPI. Coordinate route implementation with the module owners.
  - **Done when:** OpenAPI documents at least 20 working endpoints, includes JWT bearer support and the `Idempotency-Key` header, and the API starts with all modules registered.

- [ ] **YO-05 — Startup and health**
  - Status: IN PROGRESS — Added Development-mode migrations for the available AccountsWallet and BillerCatalog contexts, plus live SQL Server and RabbitMQ management health checks. Seed data and remaining module migrations must be integrated with the database/module owners.
  - Configure development migration/seed behavior and live dependency health checks.
  - **Done when:** `/api/health` reports SQL Server and RabbitMQ health accurately and is suitable for the deployment workflow.

- [ ] **YO-06 — Thin React UI**
  - Status: IN PROGRESS — Replaced the welcome screen with a responsive API-driven operations console covering auth, wallet, billers, payments, support, reconciliation, and admin actions. The end-to-end demo remains dependent on API module integration and a running backend.
  - Implement demo flows for auth, wallet/top-up/ledger, bill inquiry/payment/status/refund, support/reconciliation, and admin configuration/totals.
  - **Done when:** The required happy path and failed-payment/refund flow can be demonstrated against the running API.

- [ ] **YO-07 — RabbitMQ Compose wiring**
  - Status: IN PROGRESS — Added the RabbitMQ management container, persistent volume, broker health check, and backend connection environment settings. Publisher/consumer wiring remains with the Notifications integration handoff.
  - Add RabbitMQ and its management configuration; coordinate credentials/connection settings with Sayed.
  - **Done when:** Broker health is visible in Compose and the API/consumers can connect using environment configuration.

- [ ] **YO-08 — Local deploy and rollback**
  - Status: IN PROGRESS — Added local deployment and rollback scripts with image snapshots and API health verification; end-to-end execution remains pending.
  - Implement `deploy/deploy-local.ps1` and `deploy/rollback.ps1`; tag/retain the previous image, deploy the new stack, and restore on rollback.
  - **Done when:** Both scripts have been exercised end-to-end and check `/api/health` after the operation.

- [ ] **YO-09 — README, deployment comparison, and prompt log**
  - Status: IN PROGRESS — Rewrote the README for the Phase 2 stack, added a two-command clean-clone walkthrough and deployment comparison, and recorded two Phase 2 prompt-log entries. Fresh-clone execution remains to be verified.
  - Status: IN PROGRESS — Rewrote the README for the Phase 2 stack, added a two-command clean-clone walkthrough and deployment comparison, and recorded two Phase 2 prompt-log entries. Fresh-clone execution remains to be verified.
  - Document clean-clone startup in exactly two commands; compare local Compose, cloud VM, and managed containers by cost, scaling, and risk; add at least 2 Phase 2 prompt-log entries.
  - **Done when:** A fresh-clone walkthrough succeeds, the comparison is one page, and at least 1 prompt entry is Rejected/Fixed.

## Handoffs and Dependencies

- **Provides:** Mock APIs and deployment scripts used by Zeyad's adapters and Sayed's integration/CI workflows.
- **Coordinates with:** Zeyad on v1/v2 biller contracts; Sayed on RabbitMQ and deployment health checks; all module owners on API route registration.
- **Sequencing:** Deliver v1 mocks before the working-monolith gate; add v2 mock support for the later isolated change request.
