# ADR-003: Module Communication

- **Status:** Accepted (Phase 2 RabbitMQ transport implemented & verified in CI run `50326852729`)
- **Decision:** Modules do not reference one another's internal projects. Synchronous core workflow steps use explicit public C# contracts in `BuildingBlocks.Application`, while post-commit side effects (`Notifications` and `Reconciliation`) communicate asynchronously via integration events evolved from in-process Observer dispatch (Stage 2) to **RabbitMQ** durable queues (Stage 3).

## Options Considered & Trade-Offs

| Option | Strengths | Weaknesses / Trade-Offs | Decision |
|---|---|---|---|
| **Option A: Sync Contracts (Core) + Async Integration Events (In-Process → RabbitMQ)** | Keeps validation, fee quote, fraud check, and atomic wallet hold fast (<1 ms internal overhead, single SQL Server ACID transaction) while isolating slow SMS retries (`HC-5`) and reconciliation projections behind durable RabbitMQ queues with dead-letter visibility. Swapping in-process → RabbitMQ required zero edits to `PaymentProcessing`. | At-least-once broker delivery requires idempotent consumers (`EventId` unique index / primary key); without a transactional outbox, a crash between SQL commit and broker publish can drop an event. | **Chosen** |
| **Option B: Pure Synchronous In-Process / HTTP Calls Everywhere** | Simplest initial debugging; zero broker container to operate. | SMS provider `HTTP 503` outages and 3-retry backoff loops directly block API request threads or risk rolling back committed payments (violates `HC-5`, `NFR-2`, `NFR-3`, and Brief §3.4 broker evolution). | **Rejected** |
| **Option C: Full Event Choreography Across Every Payment Step (Wallet, Fraud, Biller)** | Maximum theoretical loose coupling between all 8 modules. | Turns a single atomic wallet hold (`HC-4`) into a multi-step distributed saga with eventual-consistency race windows and poor user latency for synchronous inquiry/payment feedback. | **Rejected** |

## Implementation Details & Failure Handling

- **Broker Topology:** The API publishes `PaymentNotificationEvent` to the durable `paylink.integration.events` topic exchange. The `paylink.notifications` and `paylink.reconciliation` durable queues bind independently to this event type.
- **Idempotency:** Notifications records `(EventId, Channel)` under a unique filtered index (`20261218101000_AddNotificationEventDeduplication.cs`) before sending, preventing duplicate messages on redelivery. Reconciliation stores `EventId` as the primary key of `PaymentOutcomeProjections` (`20261218100000_AddPaymentOutcomeProjection.cs`).
- **Failure Handling & Dead-Lettering:** Consumers acknowledge only after successful handler completion. Handler failures retry twice with short backoff; the third failure rejects into a queue-specific durable dead-letter queue. Invalid payloads dead-letter immediately and remain inspectable in RabbitMQ Management (`localhost:15672`).
- **Compose Verification:** `docker-compose.yml` runs `rabbitmq`, `notifications-consumer`, and `reconciliation-consumer`; `/api/health` verifies an authenticated AMQP connection, and CI run `50326852729` confirmed active consumers registered on both durable queues.
- **Remaining Trade-Off:** The publisher currently dispatches after SQL commit without a transactional outbox; payment finality remains strictly independent of broker availability (`PublishNotificationSafelyAsync`).
