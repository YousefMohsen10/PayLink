# ADR-001: Relational Database Engine

- **Status:** Accepted as the team's current choice; update the existing requirements pack before Phase 1 freeze.
- **Decision:** Use Microsoft SQL Server.
- **Context:** The requirements pack lists PostgreSQL as tentative and explicitly asks Members 2 and 3 to confirm the final engine. The team has selected SQL Server.
- **Consequences:** Use EF Core SQL Server provider; `decimal(18,2)` for money; C# `decimal`; UTC `datetime2`; SQL Server transactions and an explicit concurrency strategy for atomic wallet holds; SQL Server migrations, constraints and indexes; preserve ledger-derived balances and unique `(AccountId, IdempotencyKey)`.
- **Not included:** Docker SQL Server service configuration and migrations are implementation/DevOps work.
- **Alternative considered:** PostgreSQL, the tentative choice in the current requirements pack.
