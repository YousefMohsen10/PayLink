# PayLink — .NET 10 Modular Monolith Structure

This starter contains project structure, project references, design diagrams, and architecture decisions only. It deliberately does not implement business use cases or DevOps deliverables.

## Selected stack
- Backend: .NET 10 / ASP.NET Core 10.
- Architecture: Modular Monolith + Clean Architecture.
- Database: **Microsoft SQL Server** (team decision; replaces the tentative PostgreSQL option in the existing requirements pack).
- ORM: EF Core SQL Server provider.
- Frontend: React (placeholder only).

## Layout
- `src/Backend/Modules/<Module>/` — eight isolated business modules; each has Domain, Application, Infrastructure.
- `src/Backend/BuildingBlocks/` — shared technical abstractions only.
- `src/Backend/PayLink.Api/` — future HTTP host and composition root.
- `tests/` — unit, integration, architecture test projects.
- `docs/design/` — PlantUML diagrams.
- `docs/adr/` — architecture decision records.
- Docker, Compose, GitHub Actions, env and mock-biller Dockerfiles — empty placeholders for the DevOps owner.

## Eight modules
1. AccountsWallet (Accounts and Wallet)
2. BillerCatalog (Biller Catalog)
3. PaymentProcessing (Payment Processing)
4. BillerIntegration (Biller Integration)
5. FeesCommissions (Fees and Commissions)
6. Notifications
7. FraudChecks (Fraud Checks)
8. Reconciliation

## Dependency rules
- Domain: no project references.
- Application: own Domain + BuildingBlocks.Application.
- Infrastructure: own Application + Domain + BuildingBlocks.Infrastructure.
- BuildingBlocks.Application: BuildingBlocks.Domain.
- BuildingBlocks.Infrastructure: BuildingBlocks.Application + Domain.
- API: each module's Application and Infrastructure; composition root only.
- No direct module-to-module internal project references. Use explicit public contracts / integration events.

## SQL Server notes
Use C# `decimal` and SQL Server `decimal(18,2)` for all money; use UTC `datetime2`; enforce `(AccountId, IdempotencyKey)` uniqueness; use transactions and an explicit concurrency-control strategy for wallet holds. Wallet balances remain ledger-derived; do not add mutable balance columns as an alternative source of truth.

## Scope deliberately left to implementation owners
No entities, business logic, use cases, repositories, EF configurations, migrations, controllers, auth, Docker content, Compose services, CI workflow logic, mock biller implementations, or React app implementation are included. The existing `docs/requirements.md` is not copied or overwritten.

> The current requirements pack lists PostgreSQL as tentative / to be confirmed. Since the team has now selected SQL Server, update the existing `docs/requirements.md` stack and handoff sections before the Phase 1 stack is frozen.

Open `PayLink.sln` in Visual Studio. The API bootstrap and DevOps files are intentionally unfinished; this is a structural baseline, not a runnable application yet.
