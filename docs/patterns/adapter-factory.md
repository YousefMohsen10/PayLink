# Design Pattern #4 — Adapter + Factory (`BillerIntegration`)

## 1. Problem

ElectroCo uses REST/JSON, AquaCo uses SOAP/XML, and TopUpNet acknowledges asynchronously. If `PaymentProcessing` knew those transports, every provider or ElectroCo v2 change would alter payment logic.

## 2. Code before refactoring

The early integration scaffold had only `IBillerGateway`; callers would have needed provider `if` branches and transport types directly in the payment workflow.

## 3. AI refactoring prompt and answer

**Prompt:** Build protocol-specific adapters behind `IBillerAdapter` and expose only the neutral `IBillerGateway` contract. Preserve `decimal` money and normalize all provider outcomes to `Completed`, `Failed`, `Accepted`, or `Unknown`.

**Answer:** Added `ElectroCoAdapter`, `AquaCoAdapter`, and `TopUpNetAdapter`; `BillerGatewayService` resolves an adapter by normalized biller code (the factory responsibility) and records a provider-neutral transaction.

## 4. Human critique

The first design treated all HTTP failures as `Failed`, which would wrongly release a wallet hold after an ambiguous timeout. We corrected the gateway so transport timeout/unavailability becomes `Unknown`; `PaymentProcessing` preserves the hold and retry scheduling starts at 1/5/15 minutes. AquaCo amount/refusal outcomes remain definitive failures.

## 5. Final code and mapping

- Contract/factory seam: `Application/Abstractions/IBillerAdapter.cs`, `Services/BillerGatewayService.cs`
- REST adapter: `Infrastructure/Adapters/ElectroCoAdapter.cs`
- SOAP adapter: `Infrastructure/Adapters/AquaCoAdapter.cs`
- Async adapter: `Infrastructure/Adapters/TopUpNetAdapter.cs`
- Tests: `tests/UnitTests/BillerIntegration/BillerIntegrationWorkflowTests.cs`

Adding a provider requires an adapter plus configuration/registration in BillerIntegration; no payment, wallet, or catalog implementation file changes.
