# ADR-002: Modular Monolith with Clean Architecture

- **Status:** Accepted (Phase 1 Baseline)
- **Decision:** One deployable ASP.NET Core host (`PayLink.Api`) with eight business modules (`AccountsWallet`, `BillerCatalog`, `PaymentProcessing`, `BillerIntegration`, `FeesCommissions`, `Notifications`, `FraudChecks`, `Reconciliation`). Every module has `Domain`, `Application`, and `Infrastructure` projects.
- **Rationale:** Clear business boundaries and independent testability now, with a clean extraction path if a module becomes a microservice or independent event-driven worker in Phase 2 and beyond.
- **Constraints:** No direct module-to-module internal project references. Cross-module collaboration uses explicit public contracts and integration events. `BuildingBlocks` contains technical primitives only.
