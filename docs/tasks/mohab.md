# Mohab Naser — Phase 2 Task Plan

> **Role:** Architecture Evolution & Core Domain Lead  
> **Owns:** PaymentProcessing, FeesCommissions, FraudChecks, and Final Report  
> **Global status and contribution history:** [`state.md`](../../state.md)

## Working Agreement

- Task IDs are stable references shared with the global register.
- `[x]` means the acceptance criteria are met; `[ ]` means unfinished. Add `Status: IN PROGRESS` or `Status: BLOCKED` beside a task when applicable.
- Before marking a task complete, update the matching `state.md` row and add a dated Progress Log entry with evidence.
- Keep module internals isolated; use the shared BuildingBlocks contracts for cross-module calls.

## Tasks

- [x] **MO-01 — PaymentProcessing domain and orchestration**
  - Status: DONE
  - Implement the 8-state, 9-transition payment state machine and append-only state history.
  - Orchestrate inquiry/payment using the shared catalog, fee, fraud, wallet, and biller contracts.
  - **Done when:** Legal transitions succeed; illegal transitions throw the domain error; state history is tested; `Unknown` is never auto-refunded and `Completed` remains terminal.

- [x] **MO-02 — Idempotency and HC-1**
  - Status: DONE
  - Scope the idempotency key to the account and store a SHA-256 hash of the request payload.
  - **Done when:** Identical replay returns the original result, a key reused with a different payload returns `409 Conflict`, and HC-1 tests cover both paths.

- [x] **MO-03 — FeesCommissions and TDD Feature #3**
  - Status: DONE
  - Implement fixed, percentage-with-minimum, and tiered strategies plus promotion configuration.
  - Use `decimal` and `MidpointRounding.AwayFromZero`; calculate 40% agent commission only when payment completes and zero commission during a promotion.
  - **Done when:** Tests cover the 2.50 EGP fixed fee, 1.5% mobile fee with 1.00 EGP minimum, 200 EGP tier boundary, promotion validity, and commission; separate `[RED]`, `[GREEN]`, `[REFACTOR]` commits are visible.

- [x] **MO-04 — FraudChecks**
  - Status: DONE
  - Implement blocked-account, single-payment, daily-limit, and velocity rules with configurable values.
  - Enforce the specified 5–10,000 EGP payment range, 5,000/30,000 EGP Basic/Verified daily limits using the Africa/Cairo day, and a 10-minute block after more than 5 attempts in 60 seconds.
  - **Done when:** Rule ordering, short-circuit reasons, boundaries, and manual block/unblock behavior are covered by tests.

- [x] **MO-05 — Payment and support endpoints**
  - Status: DONE
  - Deliver inquiry, pay, status, support timeline, refund-request, and support refund-decision behavior.
  - **Done when:** Routes match the shared API contract; authorization, full payment history, and the post-completion refund workflow have tests.

- [x] **MO-06 — Fee and fraud administration**
  - Status: DONE
  - Deliver runtime fee/promotion and fraud-limit configuration endpoints.
  - **Done when:** Changes take effect without redeployment, require the intended role, are audited, and have endpoint tests.

- [x] **MO-07 — Pattern dossiers**
  - Status: DONE
  - Write State, Strategy, and Chain of Responsibility dossiers under `docs/patterns/`.
  - **Done when:** Each dossier includes the problem, before-code, AI prompt/answer, specific human critique, final code, and repository folder mapping. (`docs/patterns/README.md`, `state.md`, `strategy.md`, `chain-of-responsibility.md`)

- [x] **MO-08 — Architecture analysis**
  - Status: DONE
  - Expand ADR-002 with explicit alternatives and trade-offs; write the one-page Performance, Availability, and Modifiability analysis.
  - **Done when:** Both documents reflect the implemented modular-monolith/event evolution and are linked from the project documentation. (`docs/adr/ADR-002-modular-monolith.md`, `docs/quality-analysis.md`)

- [x] **MO-09 — Prompt log**
  - Status: DONE
  - Add at least 2 Phase 2 entries for owned work.
  - **Done when:** At least 2 entries record a concrete Rejected/Fixed critique and the resulting decision. (Entries #16, #17, and #18 in `docs/prompt-log.md` — 2 Fixed, 1 Rejected & Fixed)

- [x] **MO-10 — Final Report**
  - Status: DONE
  - Assemble the team sections, evidence, and AI lessons/counts into the Final Report PDF.
  - **Done when:** The PDF is at most 15 pages and has been visually checked for completeness and layout. (`docs/final-report/PayLink_Phase2_Final_Report.pdf`, visually verified at exact 15/15 pages; rebuildable in one command via `python docs/final-report/build_final_report.py` after remaining team branches merge)

## Handoffs and Dependencies

- **Consumes:** Zeyad's BuildingBlocks contracts; Sayed consumes payment events published by PaymentProcessing.
- **Coordinates with:** Sayed on event payloads, audit behavior, and HC-1 integration tests; API route integration with Youssef.
- **TDD rule:** Keep the failing-test, implementation, and refactoring commits distinct; do not squash the chain.
