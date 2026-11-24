# ADR-002: Modular Monolith with Clean Architecture

- **Status:** Proposed baseline for team review.
- **Decision:** One deployable ASP.NET Core host with eight business modules. Every module has Domain, Application, and Infrastructure projects.
- **Rationale:** Clear business boundaries and independent testability now, with an extraction path if a module becomes a microservice later.
- **Constraints:** No direct module-to-module internal project references. Cross-module collaboration uses explicit public contracts and integration events. BuildingBlocks contains technical primitives only.
