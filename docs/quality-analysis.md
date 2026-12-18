# PayLink — Quality Attribute Analysis (Performance, Availability & Modifiability)

> **Scope (Student Brief §4 #4):** Dedicated one-page architectural evaluation of **Performance**, **Availability**, and **Modifiability** for PayLink's `.NET 10` Modular Monolith + Clean Architecture + SQL Server + RabbitMQ Event-Driven Evolution (`ADR-001`–`ADR-003`).  
> **Author:** Mohab Naser (Phase 2 Architecture Evolution & Core Domain Lead)

---

## 1. Performance (`NFR-2`: ≥ 100 Payments/Sec Sustained for 1 Minute)

### Architectural Mechanisms Supporting Performance
- **Zero Inter-Service Network Hops on the Critical Path:** Executing `BillerCatalog -> FeesCommissions -> FraudChecks -> AccountsWallet` inside one ASP.NET Core 10 process avoids 4–5 internal HTTP/JSON round-trips per payment. In-process strategy evaluation (`IFeeStrategy`), chain-of-responsibility fraud checks (`FraudRuleChain`), and stateless singleton `IPaymentState` instances (`PaymentStateRegistry`) keep pure domain execution under `< 1 ms` with minimal GC allocation pressure.
- **Asynchronous Offloading of Slow Side Effects:** `PaymentOrchestratorService` never waits on SMS/Push HTTP retries (`Notifications`) or nightly settlement parsing (`Reconciliation`). Publishing `PaymentNotificationEvent` decouples notification latency completely from the payment response path—first via an in-process observer and then asynchronously through RabbitMQ queues.
- **Targeted SQL Server Indexing & Async I/O:** Every repository uses `async`/`await` end-to-end (`EF Core 10` non-blocking I/O) with composite indexes on hot read paths: `UNIQUE(AccountId, IdempotencyKey)` on `IdempotencyRecords`, `UNIQUE(PaymentReference)` on `Payments`, `(AccountId, AttemptedAtUtc)` on `FraudPaymentAttempts`, and `(BillerCode, IsActive)` on `FeeRules`.

### Bottlenecks, Trade-Offs & Mitigations
- **Hot-Wallet Row Contention (`HC-4`):** Serializing concurrent holds on the *same* wallet via SQL Server row locks / `ROWVERSION` intentionally sacrifices single-wallet parallelism to guarantee **0 negative balances** (`NFR-1`). Across thousands of distinct customer wallets, row-level locking scales linearly; for high-volume retail agent wallets, keeping transactions strictly scoped to the ledger hold insert (never holding DB locks across external biller HTTP calls!) prevents lock exhaustion.
- **Slow Synchronous Billers (`AquaCo` 2–4s):** Synchronous HTTP billers cap thread-pool throughput if blocking I/O is used. Non-blocking `HttpClient` async I/O combined with a hard 10-second cancellation timeout prevents thread starvation during slowdowns.

---

## 2. Availability & Resilience (`NFR-3`, `HC-2`, `HC-3`, `HC-5`)

### Architectural Mechanisms Supporting Availability
- **Strict 10-Second Biller Timeout + `Unknown` Safety Net (`HC-2`):** When a live biller stalls (e.g., ElectroCo takes 12s), the payment transitions `SentToBiller -> Unknown` with funds safely held rather than failing the entire API or risking double loss via premature auto-refund. Background retries (`1, 5, 15 min`) and nightly reconciliation (`FR-26`) guarantee eventual consistency without manual intervention.
- **Per-Biller Fault Isolation:** Because each biller uses its own dedicated adapter and timeout boundary (`ElectroCoAdapter`, `AquaCoAdapter`, `TopUpNetAdapter`), a 100% outage on ElectroCo does not block AquaCo or TopUpNet payments.
- **Notification Outage Decoupling (`HC-5`):** In `PaymentOrchestratorService.PublishNotificationSafelyAsync(...)`, notification dispatch executes *after* payment capture/refund commits and catches non-cancellation provider/broker exceptions. Even under a 100% SMS `HTTP 503` outage, payments still complete (`200 OK`) while `Notifications` executes up to 3 bounded retries before marking `Undelivered` (and with RabbitMQ, failed deliveries remain durably queued/dead-lettered rather than lost on API restart).
- **Idempotent Recovery Under Slow Networks & Duplicate Webhooks (`HC-1`, `HC-6`):** `IdempotencyRecords` (`UNIQUE(AccountId, IdempotencyKey)` + SHA-256 `RequestHash`) allows mobile clients to safely retry timed-out requests without double-charging, while `Payment.IsTerminal` ignores and audits duplicate TopUpNet callbacks.

### Single Points of Failure & Trade-Offs
- **Monolith Host & Single SQL Server Container (Local Deployment):** Running one `PayLink.Api` container and one SQL Server instance creates a process-level SPOF locally. *Mitigation:* Docker Compose health checks (`/api/health` verifying SQL Server + RabbitMQ), automated `:previous` image tagging and rollback script (`deploy/rollback.ps1`), and a stateless API design that scales horizontally behind a load balancer in managed cloud deployments (see Deployment Comparison).

---

## 3. Modifiability (`NFR-4`, `HC-8`, ElectroCo API v2, Runtime Config `FR-24`)

### Architectural Mechanisms Supporting Modifiability
- **Zero-Coupling Module Boundaries:** `BuildingBlocks` defines stable, protocol-neutral interfaces (`IBillerGateway`, `IFeeCalculator`, `IFraudAssessment`, `IWalletOperations`). `PayLink.ArchitectureTests` fails CI immediately if any module references another module's internal assembly.
- **Behavioral Design Patterns Targeted at High-Change Axes:**
  - *Biller Protocols (`Adapter + Factory`):* Isolates REST/JSON, SOAP/XML, async webhooks, piaster scaling, and HMAC-SHA256 signing inside `BillerIntegration`, so ElectroCo API v2 and new billers (`HC-8`) modify **0 files** in the other 7 modules.
  - *Fee Rules (`Strategy + Decorator`):* Adding a new pricing model (e.g., capped percentage or weekend discount) requires adding 1 `IFeeStrategy` class and 1 factory mapping—zero edits to `PaymentProcessing` or existing strategies.
  - *Fraud Rules (`Chain of Responsibility`):* Adding or reordering compliance checks requires registering 1 `IFraudRuleHandler` in `FraudRuleChain` without editing existing handlers.
  - *Payment Lifecycle (`State Pattern`):* Encapsulating each of the 8 states in a dedicated class prevents accidental state-machine regressions while keeping transition rules self-documenting.
- **Zero-Redeploy Runtime Configuration (`FR-24`):** Fee schedules, single-biller promotion windows, agent commission rates, single/daily limits, and velocity thresholds are persisted in SQL Server and editable via audited Admin REST endpoints (`PUT /api/admin/config/fees`, `PUT /api/admin/config/fraud-limits`), eliminating redeployments for routine policy updates.

### Trade-Off Accepted
- **Boilerplate vs. Containment:** Clean Architecture layers (`Domain` / `Application` / `Infrastructure`) and explicit `BuildingBlocks` DTOs require more files upfront than a flat N-Tier app. This upfront investment directly pays off in Phase 2 by proving strict zero-leakage containment on ElectroCo API v2, supporting safe 20-minute solo live-coding changes in the lab defense, and keeping domain unit test coverage above `84%` across core modules.
