# Sayed Al-Slamony — Phase 2 Task Plan

> **Role:** Quality, DevOps CI/CD & Event-Driven Services Lead  
> **Owns:** Notifications, Reconciliation, AuditLog, CI, integration/load testing, demo  
> **Global status and contribution history:** [`state.md`](../../state.md)

## Working Agreement

- Task IDs are stable references shared with the global register.
- `[x]` means the acceptance criteria are met; `[ ]` means unfinished. Add `Status: IN PROGRESS` or `Status: BLOCKED` beside a task when applicable.
- Before marking a task complete, update the matching `state.md` row and add a dated Progress Log entry with evidence.
- Keep payment completion independent of notification delivery; coordinate implementation-owned hard cases with their module owners.

## Tasks

- [x] **SA-01 — Notifications Observer and TDD Feature #4**
  - Status: DONE
  - Implement the in-process Observer, event templates, delivery attempts, and at most 3 retries ending in `Undelivered`.
  - **Done when:** Notification provider failure never reverses payment completion; retry attempts are recorded; HC-5 passes; separate `[RED]`, `[GREEN]`, `[REFACTOR]` commits are visible.

- [x] **SA-02 — Reconciliation and reports**
  - Status: DONE
  - Ingest settlement CSV/JSON, match reference and exact decimal amount, resolve eligible `Unknown` payments, flag discrepancies, and provide Daily Totals.
  - **Done when:** A settled payment marked failed by PayLink is flagged for review (HC-7); terminal states are not improperly mutated; report totals are tested.

- [x] **SA-03 — AuditLog**
  - Status: DONE
  - Record actor, time, reason, and relevant old/new values for money movements and administrative actions.
  - **Done when:** Audit records are immutable, covered by tests, and available through the audit-log endpoint.

- [ ] **SA-04 — RabbitMQ evolution**
  - Status: IN PROGRESS
  - Evolve Notifications and Reconciliation from in-process events to RabbitMQ consumers. RabbitMQ publisher, separate durable consumer queues, dead-letter routing, notification event/channel deduplication, and Reconciliation payment-outcome projection are implemented in progress.
  - **Done when:** Consumers handle duplicate messages idempotently, retry/dead-letter behavior is observable, and both consumers run in Compose.

- [x] **SA-05 — CI quality and coverage gate**
  - Status: DONE
  - Configure backend restore/format/build/test, frontend lint, Docker image builds, and a coverage threshold.
  - **Done when:** Push/PR CI fails on formatting/lint/test failures or domain line coverage below 70%, and publishes a readable coverage artifact.

- [x] **SA-06 — Main-branch deployment workflow**
  - Status: DONE
  - Wire main-branch local deployment to Youssef's script and verify `/api/health`.
  - **Done when:** Deployment failure is visible in CI and the rollback command/procedure is documented.
  - **Evidence:** `.github/workflows/ci.yml` adds the `Deploy full stack locally` job for `main` and the repository default branch (`develop`) (with optional persistent self-hosted runner via the `LOCAL_DEPLOY_RUNNER` repository variable), runs `deploy/deploy-local.ps1`, and verifies all ten services, `/api/health`, the website root, and the site `/api` proxy. `deploy/watch-and-deploy.sh` and `deploy/install-local-watcher.sh` provide an automatic local watcher service for team laptops. `docs/local-deployment.md` and `README.md` document the deploy, health-check, watcher, and rollback commands and behavior.

- [x] **SA-07 — Hard Case integration tests**
  - Status: DONE
  - Add deterministic end-to-end tests in `tests/IntegrationTests/`; coordinate with Mohab, Zeyad, and Youssef for feature behavior and fault toggles.
  - **Done when:** Each case asserts the required final state and side effects, and all eight cases pass in CI.
  - **Evidence:** All 8 Hard Cases pass in `tests/IntegrationTests/` (`IdempotencyHardCaseTests.cs` for HC-1, `HardCase5NotificationTests.cs` for HC-5, and `AllHardCasesIntegrationTests.cs` for HC-2, HC-3, HC-4, HC-6, HC-7, and HC-8; 12/12 passing in Release).

  | Case | Scenario to verify | Implementation coordination |
  |---|---|---|
  | HC-1 | Identical payment replay is idempotent; payload mismatch is rejected. | Mohab |
  | HC-2 | 12-second ElectroCo response becomes `Unknown`; funds remain held. | Zeyad, Youssef |
  | HC-3 | AquaCo XML refusal leads to failure/refund and notification. | Zeyad |
  | HC-4 | Concurrent wallet debits cannot overspend. | Zeyad |
  | HC-5 | SMS 503 does not fail payment; retries end as `Undelivered`. | Sayed, Youssef |
  | HC-6 | Duplicate TopUpNet success callback is ignored and logged. | Zeyad, Youssef |
  | HC-7 | Settlement discrepancy is flagged when PayLink says failed. | Sayed |
  | HC-8 | Biller onboarding/v2 changes remain isolated to BillerIntegration and configuration. | Zeyad |

- [ ] **SA-08 — Load and outage tests**
  - Status: IN PROGRESS
  - Deliver a k6/NBomber test sustaining at least 100 TPS for 60 seconds and fault-injection coverage for biller outage resilience.
  - **Done when:** Results record achieved TPS, p95 latency, and 5xx/error rate; AquaCo and TopUpNet remain usable during an ElectroCo outage.
  - **Evidence:** k6 scripts and account provisioning are implemented. Outage assertions passed; the 2026-12-19 load run completed at 77.41 TPS with p95 7,910 ms and 0.13% HTTP failures, below the 100-TPS / 250-ms targets. See [`load-test-results-2026-12-19.md`](../load-test-results-2026-12-19.md); SA-08 remains open for a passing performance rerun.

- [ ] **SA-09 — Observer dossier, ADR, and prompt log**
  - Complete the five-part Observer dossier, expand ADR-003 with explicit options/trade-offs, and add at least 2 Phase 2 prompt-log entries.
  - **Done when:** At least 1 prompt entry records a Rejected/Fixed critique, including idempotency/retry-poison handling considerations.

- [ ] **SA-10 — Demo and release gate**
  - Record the 8-minute demo and coordinate final release verification.
  - **Done when:** Demo covers architecture/boot, successful payment, failed refund flow, and main deployment; all release gates are green before the final tag is pushed.

## Handoffs and Dependencies

- **Consumes:** Payment integration events and Youssef's Mock SMS/RabbitMQ Compose services.
- **Coordinates with:** Mohab on payment event contracts; Zeyad on reconciliation state transitions; Youssef on provider faults, broker, and deployment.
- **Release rule:** Do not claim coverage, load, or hard-case completion without saved CI/test evidence.
