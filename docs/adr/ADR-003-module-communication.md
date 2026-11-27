# ADR-003: Module Communication

- **Status:** Accepted (Phase 1 Baseline)
- **Decision:** Modules do not reference one another's internal projects. Cross-module workflows use explicit public contracts and integration events.
- **Phase 2 evolution note:** Synchronous public contracts and an in-process dispatcher support baseline modular workflows, while `Notifications` and `Reconciliation` evolve to asynchronous event-driven messaging in Phase 2; the in-process dispatcher, transactional outbox, and external message broker choices remain open for Phase 2 implementation.
