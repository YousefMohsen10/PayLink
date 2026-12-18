# ADR-001: Relational Database Engine

- **Status:** Accepted (Phase 1 Final)
- **Decision:** Use Microsoft SQL Server (SQL Server 2022 Developer in Docker Compose with the EF Core SQL Server provider).
- **Context:** PayLink requires ACID relational storage with exact fixed-point monetary precision, strict uniqueness constraints, and explicit concurrency control for atomic wallet holds (`HC-4`). Microsoft SQL Server was selected and locked for Phase 1 and Phase 2; `docs/requirements.md` and `docs/design/er/paylink-er.puml` are now fully aligned on Microsoft SQL Server (`UNIQUEIDENTIFIER` primary keys matching C# `Guid`, `DECIMAL(18,2)` monetary columns, UTC `DATETIME2` timestamps with `Africa/Cairo` business-day cutoffs, append-only `LedgerEntries` with ledger-derived wallet balances and no mutable balance columns on `Wallets`, and `UNIQUE(AccountId, IdempotencyKey)`).
- **Consequences:** Use the EF Core SQL Server provider with versioned migrations committed to Git in Phase 2; enforce `DECIMAL(18,2)` for all money columns paired with C# `decimal` (`MidpointRounding.AwayFromZero`); store timestamps in UTC `DATETIME2`; use SQL Server transactions and an explicit concurrency strategy for atomic wallet holds; preserve ledger-derived balances and `UNIQUE(AccountId, IdempotencyKey)`.
- **Not included:** EF Core entity configurations and schema migrations are implemented in Phase 2 (Phase 1 establishes the SQL Server Docker service and connection-string plumbing per `docs/phase-1.md`).
- **Alternative considered:** PostgreSQL — evaluated early during initial requirements drafting, but Microsoft SQL Server was chosen for first-class `.NET 10` / EF Core ecosystem alignment and team familiarity.

## Phase 2 option review

| Option | Strength | Trade-off | Decision |
|---|---|---|---|
| SQL Server 2022 + EF Core SQL Server | Matches Docker Compose, supports `DECIMAL(18,2)`, `ROWVERSION`, filtered unique indexes, and locking hints used by HC-4. | Vendor-specific locking syntax and local Docker setup. | Chosen. |
| PostgreSQL + Npgsql | Strong open-source tooling and portable SQL. | Would require different concurrency/index conventions and invalidates the declared SQL Server stack. | Rejected. |
| SQLite/in-memory provider | Fast unit tests and no server setup. | Does not faithfully prove SQL Server locking, precision, filtered indexes, or migrations. | Unit-test aid only; not production persistence. |

**Implementation note:** one physical `PayLink` database is shared by module-owned EF Core contexts; ownership and migration boundaries are defined in [ADR-004](ADR-004-data-ownership.md).
