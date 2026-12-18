# Design Pattern #5 — Command (`BillerIntegration`)

## 1. Problem

An ambiguous biller response must not be refunded. PayLink needs durable, auditable work units for the three status re-queries and for signed TopUpNet callbacks.

## 2. Code before refactoring

The persistence model contained retry tables but no executable workflow, allowing timing logic to leak into a request handler.

## 3. AI refactoring prompt and answer

**Prompt:** Model unknown-payment status re-queries as persistent commands at 1, 5, and 15 minutes and process signed asynchronous callbacks idempotently.

**Answer:** Added `BillerRetrySchedule` command records, `BillerRetryService.ExecuteDueAsync`, and `TopUpNetCallbackService.ProcessAsync`.

## 4. Human critique

The initial suggestion retried payment submission and auto-refunded after the last retry. Both violate the payment state rules. Final behavior performs only status re-queries; an unresolved payment stays `Unknown` for reconciliation, with the hold intact.

## 5. Final code and mapping

- Commands: `Domain/Entities/BillerRetrySchedule.cs`
- Scheduler: `Application/Services/BillerRetryService.cs`
- Callback command: `Application/DTOs/BillerIntegrationDtos.cs`
- Callback handler: `Application/Services/TopUpNetCallbackService.cs`
- Endpoint: `PayLink.Api/Endpoints/BillerCallbacksEndpoints.cs`
