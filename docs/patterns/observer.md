# Design Pattern #6 — Observer Pattern & RabbitMQ Event-Driven Evolution (`Notifications` & `Reconciliation`)

> **Module:** `PayLink.Modules.Notifications` & `PayLink.Modules.Reconciliation`  
> **Repository Folder:** `src/Backend/Modules/Notifications/PayLink.Modules.Notifications.Application/Events/` & `src/Backend/BuildingBlocks/Infrastructure/Events/`  
> **TDD Commits:** `181ee37` (`[RED]`) → `5294e50` (`[GREEN]`) → `4413f17` (`[REFACTOR]`), `05c896a` → `57d2a53` → `3a04708`, and RabbitMQ evolution `ae824c1` (PR #22)

---

## 1. Problem

When a payment reaches `Completed` or `Failed -> Refunded`, PayLink must dispatch both SMS and Push notifications (`FR-22`) and update Reconciliation projections without coupling payment finality to third-party messaging uptime. If `PaymentOrchestratorService` invoked the SMS HTTP provider synchronously, an SMS `HTTP 503` outage (`HC-5`) or latency spike would stall API threads or erroneously roll back committed payments. Furthermore, Brief §3.4 requires building a clean in-process Modular Monolith first, then evolving `Notifications` and `Reconciliation` to consume events asynchronously over a message broker (**RabbitMQ**) without rewriting `PaymentProcessing`.

---

## 2. Code Before Refactoring

Without an Observer / integration-event seam, `PaymentOrchestratorService` would directly depend on concrete notification and reconciliation services:

```csharp
// Tight synchronous coupling (anti-pattern avoided by Observer seam):
payment.Complete(nowUtc, billerRef);
await paymentRepository.SaveChangesAsync(ct);

// Direct call couples payment completion to SMS HTTP 503 outages (violates HC-5 & NFR-3):
await smsGatewayClient.SendAsync(payment.PayerAccountId, "Payment Completed", ct);
await reconciliationProjectionService.RecordOutcomeAsync(payment, ct);
```

---

## 3. AI Refactoring Prompt & Answer

- **Structured Prompt Summary:** Design an `IIntegrationEventPublisher` + `IIntegrationEventHandler` Observer boundary in `BuildingBlocks` handling immutable `PaymentNotificationEvent` (`Completed` and `FailedRefunded`). Keep SMS and Push delivery strictly independent with 1 initial attempt + 3 retries → `Undelivered` (`HC-5`), then evolve the transport to RabbitMQ durable queues (`paylink.notifications`, `paylink.reconciliation`) with dead-letter queues and idempotent consumer deduplication.
- **AI Answer Summary:** Generated `PaymentNotificationEvent`, `InProcessIntegrationEventPublisher`, `PaymentNotificationObserver`, `NotificationDeliveryDispatcher`, and in Stage 3 added `RabbitMqIntegrationEventPublisher`, `RabbitMqIntegrationEventConsumer`, and `ReconciliationPaymentEventConsumer`.

---

## 4. Human Critique — Real Defects Caught & Fixed

1. **Duplicate Delivery Under At-Least-Once Broker Redelivery (Fixed):** Moving from in-process dispatch to RabbitMQ introduced at-least-once delivery; if a consumer crashed after sending SMS but before acking RabbitMQ, redelivery would create duplicate `Notification` rows. Added `EventId` deduplication via a unique filtered index (`20261218101000_AddNotificationEventDeduplication.cs`) in `Notifications` and `EventId` primary-key idempotency (`20261218100000_AddPaymentOutcomeProjection.cs`) in `Reconciliation`.
2. **SMS/Push Failure Coupling & Retry Bound (Verified & Protected):** Ensured SMS `HTTP 503` retries stop deterministically after 3 retries (4 attempts total → `Undelivered` with `LastError`) while Push continues independently on the same event (`PaymentNotificationObserver.cs` lines 26–40), and broker handler failures route to queue-specific dead-letter queues after bounded retries.
3. **Notification Payload Contract Mismatch with Mock SMS Gateway (Fixed):** Aligning `HttpNotificationProvider` with `mock-billers/SmsGateway` caught payload shape discrepancies (`accountId`/`notificationId` vs. `recipient`/`correlationId`), verified end-to-end across `HardCase5NotificationTests.cs` and Compose CI run `50326852729`.

---

## 5. Final Refactored Code & Repository Mapping

```csharp
// src/Backend/Modules/Notifications/.../Application/Events/PaymentNotificationObserver.cs
public sealed class PaymentNotificationObserver(
    NotificationDeliveryDispatcher dispatcher,
    NotificationTemplateRenderer templateRenderer,
    IDateTimeProvider dateTimeProvider) : IIntegrationEventHandler
{
    public bool CanHandle(IIntegrationEvent integrationEvent) =>
        integrationEvent is PaymentNotificationEvent;

    public async Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken ct = default)
    {
        if (integrationEvent is not PaymentNotificationEvent paymentEvent)
            throw new ArgumentException("Unsupported integration event.", nameof(integrationEvent));

        var (subject, message) = templateRenderer.Render(paymentEvent);
        foreach (var channel in new[] { NotificationChannel.Sms, NotificationChannel.Push })
        {
            var notification = new Notification(
                paymentEvent.AccountId, paymentEvent.PaymentId, paymentEvent.EventType.ToString(),
                channel, subject, message, dateTimeProvider.UtcNow, paymentEvent.EventId);
            await dispatcher.DeliverAsync(notification, ct);
        }
    }
}
```

- **Event Contract & Transport:** `src/Backend/BuildingBlocks/Application/Contracts/Events/PaymentNotificationEvent.cs`, `src/Backend/BuildingBlocks/Infrastructure/Events/RabbitMqIntegrationEventPublisher.cs`, `RabbitMqIntegrationEventConsumer.cs`
- **Observers / Consumers:** `PaymentNotificationObserver.cs` (`paylink.notifications`), `ReconciliationPaymentEventConsumer.cs` (`paylink.reconciliation`)
- **Tests:** `tests/IntegrationTests/HardCase5NotificationTests.cs`, `tests/UnitTests/PaymentNotificationObserverTests.cs`, `tests/UnitTests/NotificationDeliveryTests.cs` (`Notifications.Domain` coverage: **90.91%**)
