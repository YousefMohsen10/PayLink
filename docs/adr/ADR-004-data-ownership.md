# ADR-004: Module-Owned Data and Integration Records

- **Status:** Accepted
- **Date:** 2026-12-18
- **Owners:** Zeyad Abdel-Monem; reviewed by the PayLink team
- **Related:** [ADR-001](ADR-001-database-engine.md), [ADR-002](ADR-002-modular-monolith.md), [ADR-003](ADR-003-module-communication.md)

## Context

PayLink runs as one modular-monolith process and uses one SQL Server database named `PayLink`. A single database does not mean a shared data model: financial correctness and future extraction depend on preventing arbitrary cross-module writes.

## Options considered

| Option | Benefits | Cost / reason not selected |
|---|---|---|
| One shared `DbContext` and cross-module foreign keys | Smallest initial code surface | Makes any module able to mutate wallet, payment, or catalog data; blocks independent migration and extraction. |
| Separate physical database per module | Strong runtime isolation | Distributed transactions/sagas for Hold → biller → Capture/Release are premature operational complexity for this four-person project. |
| One SQL Server database with a `DbContext` and migrations per module | ACID local workflow plus explicit logical ownership | Requires architecture tests and team discipline. **Chosen.** |

## Decision

`PayLink` remains one SQL Server database. Each module exclusively owns its tables, EF Core `DbContext`, configurations, migrations, and repository implementation. Other modules communicate through BuildingBlocks contracts or integration events; they do not reference another module's entities, repository, or context.

| Owner | Tables / records |
|---|---|
| AccountsWallet | Accounts, AgentProfiles, Wallets, WalletHolds, LedgerEntries |
| BillerCatalog | Billers, BillerServices, BillerRequiredFields |
| BillerIntegration | BillerTransactions, BillerCallbackLogs, BillerRetrySchedules |
| PaymentProcessing | Payments, PaymentStateHistories, IdempotencyRecords, RefundRequests |

## Consequences

- EF migrations are applied once per `DbContext` to the same connection string.
- BillerIntegration records external attempts and callbacks but cannot mutate payment or wallet aggregates; it asks the PaymentProcessing public service through the API composition root.
- SQL Server transactions remain local for wallet holds, while duplicate callback/retry evidence remains independently auditable.
- A later extraction can move a module's owned tables behind a service boundary without rewriting unrelated modules.
