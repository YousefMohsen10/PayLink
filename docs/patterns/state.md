# Design Pattern #1 — State Pattern (`PaymentProcessing`)

> **Owner:** Mohab Naser (`@mohabnaser`)  
> **Module:** `PaymentProcessing` (`PayLink.Modules.PaymentProcessing.Domain`)  
> **TDD Commits:** `ac37278` `[RED]` → `95c4f2f` `[GREEN]` → `f9b7e14` `[REFACTOR]`  
> **Test Evidence:** 64-edge exhaustive 8×8 transition matrix test (`PaymentStatePatternTests.cs` — strictly 9 legal, 55 illegal) + `87.69%` Coverlet domain line coverage.

---

## 1. Problem

PayLink's payment lifecycle (Student Brief §2.5) specifies **strictly 8 states** (`Initiated`, `FundsHeld`, `Rejected`, `SentToBiller`, `Completed`, `Failed`, `Unknown`, `Refunded`) and **strictly 9 legal transitions**. Three states (`Completed`, `Rejected`, `Refunded`) are terminal with zero outgoing edges, and `Unknown` must **never** transition directly to `Refunded` (no automatic refund before confirmed biller refusal or nightly reconciliation non-receipt).

In our initial `[GREEN]` implementation (`95c4f2f`), every lifecycle method on the `Payment` aggregate (`HoldFunds`, `Reject`, `SendToBiller`, `Complete`, `Fail`, `MarkUnknown`, `Refund`) repeated ad-hoc `if (State != ...)` guards alongside a separate `switch` table in `CanTransitionTo(...)`. As transition side effects grew (recording `CompletedAtUtc`, `BillerTransactionReference`, `FailureReason`, and domain-specific error messages for `Unknown -> Refunded`), two real maintainability risks emerged:
1. **Guard-vs-table drift:** `CanTransitionTo` and each individual transition method could easily fall out of sync when adding metadata updates or new error rules.
2. **High-stakes financial corruption risk:** One missing `if` guard could permit an illegal shortcut such as `Unknown -> Refunded` (double financial loss if the biller later settled) or `Completed -> Failed` (mutating settled accounting history).

---

## 2. Code Before Refactoring (Commit `95c4f2f`)

```csharp
// src/Backend/Modules/PaymentProcessing/.../Domain/Entities/Payment.cs (before State refactoring)
public bool CanTransitionTo(PaymentState targetState) =>
    (State, targetState) switch
    {
        (PaymentState.Initiated, PaymentState.FundsHeld) => true,
        (PaymentState.Initiated, PaymentState.Rejected) => true,
        (PaymentState.FundsHeld, PaymentState.SentToBiller) => true,
        (PaymentState.SentToBiller, PaymentState.Completed) => true,
        (PaymentState.SentToBiller, PaymentState.Failed) => true,
        (PaymentState.SentToBiller, PaymentState.Unknown) => true,
        (PaymentState.Unknown, PaymentState.Completed) => true,
        (PaymentState.Unknown, PaymentState.Failed) => true,
        (PaymentState.Failed, PaymentState.Refunded) => true,
        _ => false
    };

public void Complete(string? billerReference, DateTimeOffset completedAtUtc, string reason, Guid? actorId, string actorType)
{
    if (State is not (PaymentState.SentToBiller or PaymentState.Unknown))
        throw new InvalidPaymentTransitionException(State, PaymentState.Completed);

    if (!string.IsNullOrWhiteSpace(billerReference))
        BillerTransactionReference = billerReference.Trim();

    CompletedAtUtc = completedAtUtc;
    ApplyTransition(PaymentState.Completed, reason, actorId, actorType, completedAtUtc);
}

public void Refund(DateTimeOffset changedAtUtc, string reason, Guid? actorId, string actorType)
{
    if (State != PaymentState.Failed)
        throw new InvalidPaymentTransitionException(State, PaymentState.Refunded);

    ApplyTransition(PaymentState.Refunded, reason, actorId, actorType, changedAtUtc);
}
```

---

## 3. AI Refactoring Prompt & Summary of Answer

**Prompt (Structured):**
- **Role:** Senior .NET 10 DDD Architect specializing in financial state machines and EF Core aggregates.
- **Context:** Refactor `Payment.cs` in `PayLink.Modules.PaymentProcessing.Domain` from scattered `if`/`switch` status guards into the GoF State pattern while keeping all 8 TDD tests in `PaymentStateMachineAndIdempotencyTests.cs` passing.
- **Constraints:** Preserve the exact 8 `PaymentState` values and 9 legal transitions from §2.5; enforce terminal states (`Completed`, `Rejected`, `Refunded`); forbid direct `Unknown -> Refunded`; ensure EF Core SQL Server persistence can materialize `Payment` cleanly without null state references; keep append-only `PaymentStateHistory` intact.
- **Output format:** `IPaymentState` interface, base class, 8 concrete state classes, and updated `Payment` aggregate.

**Summary of AI Answer:**
The AI proposed an `IPaymentState` interface with 8 concrete classes (`InitiatedState`..`RefundedState`), storing a private mutable field `private IPaymentState _currentState = new InitiatedState();` inside `Payment`, instantiating `new <Next>State()` on every transition, and adding an optional `RefundAfterTimeout()` override on `UnknownState` that moved `Unknown -> Refunded` once `RetryCount >= 3`.

---

## 4. Human Critique (Defects Caught & Rejected/Fixed)

We audited the AI refactoring against §2.5, EF Core 10 materialization behavior, and `NFR-2` (100 TPS throughput) and caught **three concrete defects**:

1. **EF Core Rehydration Bug (`NullReferenceException` / Desynchronized State — Fixed):** Storing a separate mutable `_currentState` field initialized only inside `Payment.Initiate(...)` leaves `_currentState` either `null` or stuck on `InitiatedState` when EF Core rehydrates an existing `Completed` or `Unknown` row from SQL Server via the private parameterless constructor. **Fix:** Removed the mutable field completely and resolved the active state on demand from the persisted `PaymentState` enum via a stateless lookup (`private IPaymentState CurrentState => PaymentStateRegistry.From(State);`).
2. **Severe Domain Invariant Violation (`Unknown -> Refunded` — Rejected):** The AI invented an automatic refund path on `UnknownState` after 3 retries. This directly violates Student Brief §2.5 (*"A payment in `Unknown` is never refunded automatically: money is only returned once the system is sure the biller did not receive it"*). **Fix:** Rejected that method outright; `UnknownState.Refund(...)` explicitly throws `InvalidPaymentTransitionException` with a clear message requiring `Unknown -> Failed -> Refunded` via confirmed biller refusal or nightly reconciliation.
3. **Unnecessary Per-Transition Heap Allocations (Fixed):** Allocating `new SentToBillerState()` / `new CompletedState()` on every transition creates avoidable GC churn at 100+ TPS (`NFR-2`). **Fix:** Made all 8 concrete state classes immutable stateless singletons (`public static readonly CompletedState Instance = new();`) mapped through `PaymentStateRegistry`.

---

## 5. Final Refactored Code & Repository Mapping (Commit `f9b7e14`)

```csharp
// src/Backend/Modules/PaymentProcessing/.../Domain/States/UnknownState.cs
public sealed class UnknownState : PaymentStateBase
{
    public static readonly UnknownState Instance = new();
    private UnknownState() { }

    public override PaymentState State => PaymentState.Unknown;
    public override bool CanTransitionTo(PaymentState targetState) =>
        targetState is PaymentState.Completed or PaymentState.Failed;

    public override void Complete(Payment payment, string? billerReference, DateTimeOffset completedAtUtc, string reason, Guid? actorId, string actorType)
    {
        payment.RecordCompletionMetadata(billerReference, completedAtUtc);
        payment.ApplyStateTransition(CompletedState.Instance, reason, actorId, actorType, completedAtUtc);
    }

    public override void Fail(Payment payment, string reason, DateTimeOffset changedAtUtc, Guid? actorId, string actorType)
    {
        payment.SetFailureReason(reason);
        payment.ApplyStateTransition(FailedState.Instance, reason, actorId, actorType, changedAtUtc);
    }

    public override void Refund(Payment payment, DateTimeOffset changedAtUtc, string reason, Guid? actorId, string actorType) =>
        throw new InvalidPaymentTransitionException(
            PaymentState.Unknown,
            PaymentState.Refunded,
            "Payments in Unknown state can never be auto-refunded directly; confirm failure first (Unknown -> Failed -> Refunded).");
}

// src/Backend/Modules/PaymentProcessing/.../Domain/Entities/Payment.cs (after refactoring)
private IPaymentState CurrentState => PaymentStateRegistry.From(State);
public bool IsTerminal => CurrentState.IsTerminal;
public bool CanTransitionTo(PaymentState targetState) => CurrentState.CanTransitionTo(targetState);
public void HoldFunds(DateTimeOffset changedAtUtc, string reason = "Wallet hold placed", Guid? actorId = null, string actorType = "SYSTEM") =>
    CurrentState.HoldFunds(this, changedAtUtc, reason, actorId, actorType);
```

### Repository Mapping
- **Domain States:** `src/Backend/Modules/PaymentProcessing/PayLink.Modules.PaymentProcessing.Domain/States/`
  - `IPaymentState.cs`, `PaymentStateBase.cs`, `PaymentStateRegistry.cs`
  - `InitiatedState.cs`, `FundsHeldState.cs`, `RejectedState.cs`, `SentToBillerState.cs`, `CompletedState.cs`, `FailedState.cs`, `UnknownState.cs`, `RefundedState.cs`
- **Aggregate:** `src/Backend/Modules/PaymentProcessing/PayLink.Modules.PaymentProcessing.Domain/Entities/Payment.cs`
- **Tests:** `tests/UnitTests/PaymentProcessing/PaymentStateMachineAndIdempotencyTests.cs`, `tests/UnitTests/PaymentProcessing/PaymentStatePatternTests.cs`
