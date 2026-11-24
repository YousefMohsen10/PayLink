# PayLink PlantUML Design Pack

1. `use-case/paylink-use-case.puml` — five primary actors and external systems.
2. `class/paylink-domain-class.puml` — wallet ledger, payment lifecycle, adapters, fee/fraud strategies, refund, audit and reconciliation.
3. `sequence/pay-bill.puml` — idempotency, fraud, hold, dispatch, settlement and async notification.
4. `sequence/failed-payment-hold-release.puml` — definitive refusal and hold release.
5. `state/payment-state.puml` — exact eight states and nine legal transitions from the requirements.
6. `er/paylink-er.puml` — normalized SQL Server-oriented model and `decimal(18,2)` money.
7. `component/paylink-modular-monolith.puml` — host, modules, database and external integrations.

Review these diagrams against the existing `docs/requirements.md`; they are design artifacts, not implementation.
