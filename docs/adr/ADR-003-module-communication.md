# ADR-003: Module Communication

- **Status:** Proposed baseline for team review.
- **Decision:** Modules do not reference one another's internal projects. Cross-module workflows use explicit public contracts / integration events.
- **Implementation note:** The in-process dispatcher, outbox, and external message broker choices remain open for implementation.
