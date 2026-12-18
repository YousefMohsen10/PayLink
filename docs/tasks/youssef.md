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

- [x] **YO-01 — Environment and Compose foundation**
  - Status: DONE — `.env.example` and Compose wiring cover SQL Server, API, frontend, RabbitMQ, ElectroCo, AquaCo, TopUpNet, and SmsGateway. CI run `50289750639` passed `docker compose config --quiet`, built the backend/frontend images, started all eight services, verified `/api/health` as `Healthy`, and completed teardown. `.env.example` contains local-development placeholders, not production credentials.
  - Add `.env.example` and wire SQL Server, backend, frontend, RabbitMQ, ElectroCo, AquaCo, TopUpNet, and SmsGateway into Compose.
  - **Done when:** `docker compose config` validates the stack, required containers start, and the example configuration contains no real credentials.

- [x] **YO-02 — Mock billers and SMS**
  - Status: DONE — Mock provider routes, fault toggles, integration tests, and SMS provider compatibility are included in this branch; CI run 50280559727 passed all four jobs.
  - Build Dockerized ElectroCo v1, AquaCo SOAP/XML, TopUpNet asynchronous callback, and Mock SMS/Push services.
  - **Done when:** Fault toggles support HC-2 (12-second timeout), HC-3 (AquaCo refusal), HC-5 (SMS 503), HC-6 (duplicate callback), load-test fast mode, and SMS message inspection.

- [x] **YO-03 — ElectroCo v2 mock**
  - Status: DONE — v2 routes, integer-piaster contract, HMAC verification, scoped faults, and integration tests are implemented on `feature/mock-billers`; CI run 50046801804 passed all four jobs.
  - Add v2 routes, renamed JSON fields, integer piasters, HMAC-SHA256 verification, and delay/outage toggles.
  - **Done when:** Contract tests demonstrate valid/invalid signature handling and the v2 mock supports Zeyad's isolated change-request tests.

- [x] **YO-04 — API host and OpenAPI**
  - Status: DONE — API host registers all eight modules, configures JWT bearer/RBAC and Problem Details, applies all available development migrations and seeders, and exposes the mapped endpoint groups. CI run `50310460732` passed the full-stack Compose smoke test, verified `/openapi/v1.json` contains at least 20 operations plus the JWT Bearer scheme and `Idempotency-Key` header, and completed the authentication smoke test. BillerIntegration registers the ElectroCo (v1/v2), AquaCo, and TopUpNet adapters through `IBillerGateway`.
  - Wire module registration, JWT/RBAC, RFC-7807 errors, and Swagger/OpenAPI. Coordinate route implementation with the module owners.
  - **Done when:** OpenAPI documents at least 20 working endpoints, includes JWT bearer support and the `Idempotency-Key` header, and the API starts with all modules registered.

- [x] **YO-05 — Startup and health**
  - Status: DONE — Development startup applies all currently available EF migrations (AccountsWallet, BillerCatalog, BillerIntegration, Notifications, and Reconciliation) and idempotently seeds AccountsWallet and BillerCatalog. `/api/health` performs bounded live SQL Server connectivity and RabbitMQ TCP reachability checks, reports each dependency, and returns HTTP 503 when either is unhealthy. CI run `50289750639` started the full Compose stack and verified the endpoint returned `Healthy`; the same run exercised deploy/rollback health verification.
  - Configure development migration/seed behavior and live dependency health checks.
  - **Done when:** `/api/health` reports SQL Server and RabbitMQ health accurately and is suitable for the deployment workflow.

- [ ] **YO-06 — Thin React UI**
  - Status: IN PROGRESS — React console covers all currently mapped operational endpoints: health, auth/account verification, customer wallet and agent cash top-up, public/admin biller and service CRUD, inquiry/payment/status/refund, support, reconciliation upload/reports/totals, audit logs, fees, and fraud controls. Request payloads are aligned with the backend DTOs, top-up idempotency keys are generated and sent in the expected header/body, and absolute API URLs are now accepted by the request-path control. CI run `50310460732` passed `npm ci`, lint, production build, and the full-stack Compose/OpenAPI/auth smoke checks. Browser-driven happy-path and failed-payment/refund execution against the running API still needs explicit end-to-end validation.
  - Implement demo flows for auth, wallet/top-up/ledger, bill inquiry/payment/status/refund, support/reconciliation, and admin configuration/totals.
  - **Done when:** The required happy path and failed-payment/refund flow can be demonstrated against the running API.

- [ ] **YO-07 — RabbitMQ Compose wiring**
  - Status: IN PROGRESS — RabbitMQ management service, persistent volume, health check, and backend management credentials are configured. RabbitMQ event publisher/consumer integration remains with Sayed.
  - Add RabbitMQ and its management configuration; coordinate credentials/connection settings with Sayed.
  - **Done when:** Broker health is visible in Compose and the API/consumers can connect using environment configuration.

- [x] **YO-08 — Local deploy and rollback**
  - Status: DONE — `deploy/deploy-local.ps1` validates Compose, snapshots prior application image tags, builds and deploys the full stack, and waits for `/api/health`; deployment failure attempts automatic restoration. `deploy/rollback.ps1` restores the saved image tags, recreates the stack without rebuilding, and waits for health. CI run `50289750639`, job `Compose startup and deploy rollback`, successfully exercised both scripts end-to-end: deployment reported `PayLink deployment completed and API health check passed`, rollback reported `Rollback completed and API health check passed`, and `/api/health` returned `Healthy` with SQL Server and RabbitMQ both Healthy.
  - Implement `deploy/deploy-local.ps1` and `deploy/rollback.ps1`; tag/retain the previous image, deploy the new stack, and restore on rollback.
  - **Done when:** Both scripts have been exercised end-to-end and check `/api/health` after the operation.

- [x] **YO-09 — README, deployment comparison, and prompt log**
  - Status: DONE — `README.md` documents clean-clone startup in exactly two PowerShell commands (`Copy-Item .env.example .env` and `docker compose up --build`). The GitHub Actions clean checkout smoke job copies the example environment, builds and starts the full Compose stack, verifies all eight services and live API dependency health, and passed in CI run `50289750639`. `docs/deployment-comparison.md` is a concise 434-word comparison of local Compose, a cloud VM, and managed containers covering cost, scaling, and risks. `docs/prompt-log.md` contains five Phase 2 entries for Youssef, each with a `Fixed` verdict describing the reviewed defect and correction.
  - Document clean-clone startup in exactly two commands; compare local Compose, cloud VM, and managed containers by cost, scaling, and risk; add at least 2 Phase 2 prompt-log entries.
  - **Done when:** A fresh-clone walkthrough succeeds, the comparison is one page, and at least 1 prompt entry is Rejected/Fixed.

## Handoffs and Dependencies

- **Provides:** Mock APIs and deployment scripts used by Zeyad's adapters and Sayed's integration/CI workflows.
- **Coordinates with:** Zeyad on v1/v2 biller contracts; Sayed on RabbitMQ and deployment health checks; all module owners on API route registration.
- **Sequencing:** Deliver v1 mocks before the working-monolith gate; add v2 mock support for the later isolated change request.
