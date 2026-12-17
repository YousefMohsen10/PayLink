# Design Pattern #3 — Chain of Responsibility (`FraudChecks`)

> **Owner:** Mohab Naser (`@mohabnaser`)  
> **Module:** `FraudChecks` (`PayLink.Modules.FraudChecks.Domain`)  
> **Commits:** `142715c` (initial monolithic evaluator + tests) → `5a7de3a` (Chain of Responsibility refactor) → `e696c43` (services, persistence, endpoints)  
> **Test Evidence:** 17 fraud rule, service, admin/support endpoint, and persistence tests (`FraudRuleTests.cs`, `FraudAssessmentAndAdminTests.cs`, `FraudChecksPersistenceModelTests.cs`) + `87.08%` Coverlet domain line coverage (`97.63%` application coverage).

---

## 1. Problem

Before placing any ledger hold or contacting an external utility biller, PayLink executes four independent pre-payment fraud and compliance rules (`FR-18`, `FR-19`, `FR-21`, `FR-24`):
1. **Account Block Check:** Reject immediately (`ACCOUNT_BLOCKED`) if manually blocked by Support or currently inside an active 10-minute velocity block.
2. **Single-Payment Bounds:** Enforce configurable `5.00 – 10,000.00 EGP` on **bill amount only** (`AM-01`).
3. **Daily Cumulative Limit:** Enforce configurable `5,000.00 EGP` (`Basic`) or `30,000.00 EGP` (`Verified`) on **bill amount only**, computed on the **`Africa/Cairo`** calendar day (`AM-10`).
4. **Short-Window Velocity Check:** Reject the 6th+ payment attempt within a rolling `60-second` window (`VELOCITY_LIMIT_EXCEEDED`) and trigger an automatic `10-minute` account block.

In commit `142715c`, all four rules lived in one procedural `FraudRuleEvaluator.Evaluate(...)` method. Adding a future AML rule (such as a merchant blacklist or high-risk biller cap), reordering rules, or testing a single rule in isolation required editing and recompiling the entire monolithic method.

---

## 2. Code Before Refactoring (Commit `142715c`)

```csharp
// src/Backend/Modules/FraudChecks/.../Domain/Services/FraudRuleEvaluator.cs (before Chain refactoring)
public FraudEvaluationOutcome Evaluate(FraudEvaluationContext context, FraudConfiguration config)
{
    if (context.IsManuallyBlocked)
        return FraudEvaluationOutcome.Rejected("ACCOUNT_BLOCKED", $"Account is blocked: {context.ManualBlockReason}");

    if (context.VelocityBlockedUntilUtc.HasValue && context.EvaluatedAtUtc < context.VelocityBlockedUntilUtc.Value)
        return FraudEvaluationOutcome.Rejected("ACCOUNT_BLOCKED", $"Temporarily blocked until {context.VelocityBlockedUntilUtc.Value:O}.");

    if (context.BillAmount < config.MinSinglePayment)
        return FraudEvaluationOutcome.Rejected("BELOW_MIN_SINGLE_PAYMENT", "Below minimum single payment.");

    if (context.BillAmount > config.MaxSinglePayment)
        return FraudEvaluationOutcome.Rejected("EXCEEDS_MAX_SINGLE_PAYMENT", "Exceeds maximum single payment.");

    var dailyLimit = config.GetDailyLimit(context.VerificationTier);
    if (decimal.Round(context.DailyBillAmountTotal + context.BillAmount, 2, MidpointRounding.AwayFromZero) > dailyLimit)
        return FraudEvaluationOutcome.Rejected("DAILY_LIMIT_EXCEEDED", "Daily bill-amount limit exceeded.");

    if (context.PriorAttemptsInWindow >= config.VelocityMaxAttempts)
        return FraudEvaluationOutcome.Rejected("VELOCITY_LIMIT_EXCEEDED", "Velocity threshold exceeded.", triggerVelocityBlock: true);

    return FraudEvaluationOutcome.Approved();
}
```

---

## 3. AI Refactoring Prompt & Summary of Answer

**Prompt (Structured):**
- **Role:** Senior Fintech Security & .NET 10 Domain Architect.
- **Context:** Refactor `FraudRuleEvaluator` in `PayLink.Modules.FraudChecks.Domain` into a composable Chain of Responsibility pipeline enforcing PayLink's 4 pre-payment fraud rules (`FR-18`, `FR-19`, `FR-21`, `FR-24`).
- **Constraints:** Short-circuit on the first failing rule with clear machine-readable `ReasonCode` and human message; evaluate limits strictly on `BillAmount` (excluding service fees); compute daily boundaries in `Africa/Cairo` across both Windows and Linux CI; trigger `TriggerVelocityBlock = true` on the 6th attempt inside 60 seconds (5th attempt must pass); keep `FraudRuleTests.cs` passing.
- **Output format:** `IFraudRuleHandler`, abstract base class, 4 concrete rule classes, and `FraudRuleChain` composer.

**Summary of AI Answer:**
The AI produced `IFraudRuleHandler`, `FraudRuleHandlerBase`, four concrete handlers, and a chain builder. However, the generated chain placed `SinglePaymentBoundsRule` ahead of `AccountBlockedRule`, checked `PriorAttemptsInWindow > config.VelocityMaxAttempts` in `VelocityCheckRule`, and used `DateTimeOffset.UtcNow.Date` for daily spend cutoffs.

---

## 4. Human Critique (Defects Caught & Rejected/Fixed)

Reviewing the AI's Chain of Responsibility refactoring caught **three subtle security and domain bugs**:

1. **Wrong Rule Ordering (`SinglePaymentBoundsRule` before `AccountBlockedRule` — Fixed):** Evaluating amount limits before checking whether an account is blocked leaks limit/tier behavior to suspended accounts and violates the security short-circuit order. **Fix:** Locked default chain order in `FraudRuleChain.CreateDefault()` to strictly `AccountBlockedRule -> SinglePaymentBoundsRule -> DailyLimitRule -> VelocityCheckRule` and added an explicit short-circuit regression test (`Blocked_account_rule_short_circuits_before_limits_and_velocity`).
2. **Off-by-One Velocity Threshold (`>` instead of `>=` — Fixed):** Because `PriorAttemptsInWindow` counts *previous* attempts already recorded inside the rolling 60-second window, checking `PriorAttemptsInWindow > 5` allowed the 6th attempt (`5 > 5 == false`) and only blocked the 7th, directly violating `FR-19` (*"More than 5 payments in 60 seconds blocks the account for 10 minutes"*). **Fix:** Corrected the condition in `VelocityCheckRule` to `context.PriorAttemptsInWindow >= config.VelocityMaxAttempts` so attempts #1–#5 (`PriorAttemptsInWindow = 0..4`) succeed and attempt #6 (`PriorAttemptsInWindow = 5`) rejects and triggers the 10-minute automatic block.
3. **UTC vs. Cross-Platform `Africa/Cairo` Day Cutoff (Fixed):** Using `UtcNow.Date` shifted Egypt's daily limit reset by 2 hours (`02:00` Cairo time), while hardcoding `"Egypt Standard Time"` crashes on Ubuntu GitHub Actions runners. **Fix:** Kept `CairoBusinessDay.GetUtcBounds(utcNow)` with `"Africa/Cairo"` / `"Egypt Standard Time"` fallback and verified `21:59:59 UTC` vs `22:00:00 UTC` rollover in unit tests.

---

## 5. Final Refactored Code & Repository Mapping (Commit `5a7de3a`)

```csharp
// src/Backend/Modules/FraudChecks/.../Domain/Rules/FraudRuleHandlerBase.cs
public abstract class FraudRuleHandlerBase : IFraudRuleHandler
{
    private IFraudRuleHandler? _next;

    public IFraudRuleHandler SetNext(IFraudRuleHandler next)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        return next;
    }

    public abstract FraudEvaluationOutcome Evaluate(FraudEvaluationContext context, FraudConfiguration config);

    protected FraudEvaluationOutcome PassToNext(FraudEvaluationContext context, FraudConfiguration config) =>
        _next is null ? FraudEvaluationOutcome.Approved() : _next.Evaluate(context, config);
}

// src/Backend/Modules/FraudChecks/.../Domain/Rules/FraudRuleChain.cs
public static FraudRuleChain CreateDefault() =>
    new(
    [
        new AccountBlockedRule(),
        new SinglePaymentBoundsRule(),
        new DailyLimitRule(),
        new VelocityCheckRule()
    ]);
```

### Repository Mapping
- **Domain Rules & Timezone:** `src/Backend/Modules/FraudChecks/PayLink.Modules.FraudChecks.Domain/Rules/` (`IFraudRuleHandler.cs`, `FraudRuleHandlerBase.cs`, `AccountBlockedRule.cs`, `SinglePaymentBoundsRule.cs`, `DailyLimitRule.cs`, `VelocityCheckRule.cs`, `FraudRuleChain.cs`) & `ValueObjects/CairoBusinessDay.cs`
- **Application Services:** `src/Backend/Modules/FraudChecks/PayLink.Modules.FraudChecks.Application/Services/` (`FraudAssessmentService.cs`, `FraudAdminService.cs`)
- **Tests:** `tests/UnitTests/FraudChecks/` (`FraudRuleTests.cs`, `FraudAssessmentAndAdminTests.cs`, `FraudChecksPersistenceModelTests.cs`)
