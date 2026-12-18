# ADR-002: Modular Monolith with Clean Architecture & Targeted Event-Driven Evolution

- **Status:** Accepted & Evolved (Phase 1 Baseline → Phase 2 Implementation)
- **Date:** 2026-11-24 (Phase 1 Baseline); Expanded 2026-12-17 (Phase 2 Architecture Lead — Mohab Naser)
- **Related ADRs:** [ADR-001: Database Engine](ADR-001-database-engine.md), [ADR-003: Module Communication](ADR-003-module-communication.md)
- **Related Analysis:** [One-Page Quality Attribute Analysis](../quality-analysis.md)

---

## 1. Context & Architectural Drivers

PayLink is an Egyptian digital wallet and utility bill-payment backend operated by a 4-engineer team under strict fintech invariants:
1. **Financial Correctness (`NFR-1`, `HC-1`, `HC-4`):** Zero double charges and zero negative wallet balances across concurrent payments, network retries, and duplicate biller callbacks.
2. **Sustained Peak Throughput (`NFR-2`):** Sustain `>= 100 payments/second` for 1 minute against local mock billers without unexpected 5xx failures.
3. **Fault Isolation (`NFR-3`, `HC-2`, `HC-5`):** A slow or down utility biller (e.g., ElectroCo 12s timeout) or a down SMS gateway (`HTTP 503`) must never halt payments to healthy billers or revert `Completed` payments.
4. **Protocol & Pricing Modifiability (`NFR-4`, `HC-8`):** Onboarding a new biller or absorbing the Phase 2 **ElectroCo API v2** breaking change (renamed JSON fields, pounds → piasters, HMAC-SHA256 signing) must touch **only** `BillerIntegration` and configuration—**0 files changed** in the other 7 modules.
5. **Phase 2 Event-Driven Evolution (Brief §3.4 & §4 #4):** Build a working Modular Monolith first, then evolve at least `Notifications` and `Reconciliation` to consume payment lifecycle events asynchronously over a message broker (RabbitMQ in Docker Compose).

---

## 2. Options Considered & Trade-Off Comparison

| Evaluation Dimension | Option A: Modular Monolith + Clean Architecture + Targeted RabbitMQ Evolution *(Chosen)* | Option B: Full Microservices from Day 1 (8 Services + 8 Databases) | Option C: Classic Layered N-Tier Monolith (Shared `Services` + Single `DbContext`) |
|---|---|---|---|
| **Transaction Consistency (`HC-4`)** | Single SQL Server ACID boundary with per-module `DbContext` + row-level locking on `Wallets`; zero distributed saga bugs on `Hold -> Pay -> Capture/Release`. | Requires distributed Sagas / Outbox / compensating transactions across 4+ services for every payment, multiplying failure states. | Single ACID database, but unconstrained cross-table joins encourage direct balance mutation and tight coupling. |
| **Performance (`NFR-2`: ≥100 TPS)** | In-process synchronous calls between core modules (`Catalog -> Fees -> Fraud -> Wallet`) add `< 1 ms` overhead (zero inter-service JSON/HTTP hops); async RabbitMQ offloads slow SMS/Reconciliation I/O. | 5–6 internal HTTP/gRPC hops per bill payment add latency, connection-pool pressure, and serialization overhead on local Docker hardware. | Low in-process call latency, but synchronous SMS/Reconciliation calls inside the request thread block throughput under provider slowdowns. |
| **Modifiability & Isolation (`NFR-4`, `HC-8`)** | Strict per-module `Domain`/`Application`/`Infrastructure` projects; zero cross-module internal project references enforced automatically in CI by `PayLink.ArchitectureTests` (`NetArchTest`). | Physical process isolation is strong, but shared DTO/event schema versioning across 8 repos/containers slows parallel team delivery. | Weakest isolation: any developer can inject `ElectroCoClient` or `Wallet` directly into `PaymentService`, breaking ElectroCo v2 containment. |
| **Event-Driven Evolution (§3.4)** | Clean seam already exists (`IIntegrationEventPublisher` + `PaymentNotificationEvent` in `BuildingBlocks`); swapping `InProcessIntegrationEventPublisher` to RabbitMQ requires zero edits inside `PaymentProcessing`. | Broker-based from day one, violating the brief's explicit two-stage requirement (*"build monolith first, then evolve"*). | Extracting `Notifications` or `Reconciliation` later requires untangling shared entities, foreign keys, and synchronous service calls. |
| **Operational Complexity (4-Person Team)** | 1 API container (`PayLink.Api`) + SQL Server + RabbitMQ + Mock Billers; boots in 2 commands via Docker Compose and deploys cleanly in GitHub Actions. | 8+ application containers, 8 databases/migrations, service discovery, distributed tracing—high operational risk for a 3-week sprint. | Simplest to deploy initially, but highest regression risk when 4 developers work in parallel on overlapping service classes. |

---

## 3. Decision

We adopt **Option A — Modular Monolith with Clean Architecture in `.NET 10`, evolving `Notifications` and `Reconciliation` to RabbitMQ event consumers in Phase 2**:

1. **Single Core Host (`PayLink.Api`), Eight Isolated Modules:** `AccountsWallet`, `BillerCatalog`, `PaymentProcessing`, `BillerIntegration`, `FeesCommissions`, `Notifications`, `FraudChecks`, and `Reconciliation`. Each module is split into `Domain`, `Application`, and `Infrastructure` projects.
2. **Strict Dependency Rules:**
   - Modules **never** reference another module's `Domain`, `Application`, or `Infrastructure` project.
   - All synchronous cross-module calls flow exclusively through lightweight public interfaces in `PayLink.BuildingBlocks.Application` (`IWalletOperations`, `IBillerCatalog`, `IBillerGateway`, `IFeeCalculator`, `IFraudAssessment`, `IAuditLogger`, `IDateTimeProvider`).
   - All asynchronous cross-module facts flow through `IIntegrationEventPublisher` and immutable integration records (e.g., `PaymentNotificationEvent`), isolating `PaymentProcessing` from both in-process observers (Stage 2) and RabbitMQ consumers (Stage 3).
   - `PayLink.ArchitectureTests` (`NetArchTest.Rules`) enforces these boundaries automatically on every CI build.
3. **Per-Module Persistence Ownership:** Each module owns its dedicated EF Core `DbContext` and entity configurations against SQL Server (`AccountsWalletDbContext`, `BillerCatalogDbContext`, `FeesCommissionsDbContext`, `FraudChecksDbContext`, `PaymentProcessingDbContext`, `NotificationsDbContext`), enforcing module invariants such as append-only `LedgerEntries` and append-only `PaymentStateHistories`.

---

## 4. Consequences & Mitigations

### Positive Consequences
- **Parallel 4-Member Velocity:** Locking `BuildingBlocks` interfaces first (`ZE-01`) enabled `FeesCommissions`, `FraudChecks`, `PaymentProcessing`, `Notifications`, and `mock-billers` to be developed and unit-tested concurrently with mocks and zero merge conflicts.
- **Zero-Friction Event Evolution:** `PaymentOrchestratorService` depends only on `IIntegrationEventPublisher` and wraps publication in fault-tolerant isolation (`HC-5`). Switching delivery from `InProcessIntegrationEventPublisher` to a RabbitMQ publisher/consumer requires zero edits to `PaymentProcessing`.
- **High Domain Testability:** Pure domain assemblies achieved `84.45%` (`FeesCommissions.Domain`), `87.08%` (`FraudChecks.Domain`), and `87.69%` (`PaymentProcessing.Domain`) Coverlet line coverage in milliseconds without booting SQL Server or Docker.

### Trade-Offs & Mitigations
- **Shared Runtime Process for Core Modules:** A memory leak or unhandled exception in one core module can affect the API host process. *Mitigation:* Global RFC-7807 exception handling, strict 10-second `HttpClient` timeouts per biller adapter (`HC-2`), and offloading non-critical I/O (`Notifications`, `Reconciliation`) onto asynchronous broker consumers.
- **Shared SQL Server Instance:** All modules currently share one SQL Server database instance. *Mitigation:* Logical table ownership per module `DbContext` (zero cross-module navigation properties or foreign-key coupling in EF models), giving a clean path to split schemas or databases if horizontal scaling demands it later.
