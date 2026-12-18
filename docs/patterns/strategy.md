# Design Pattern #2 — Strategy Pattern (+ Promotion Decorator) (`FeesCommissions`)

> **Owner:** Mohab Naser (`@mohabnaser`)  
> **Module:** `FeesCommissions` (`PayLink.Modules.FeesCommissions.Domain`)  
> **TDD Commits:** `6402f3a` `[RED]` → `2a4918b` `[GREEN]` → `46d44a0` `[REFACTOR]`  
> **Test Evidence:** 21 fee/strategy/admin tests (`FeeCalculationTests.cs`, `FeeStrategyTests.cs`, `FeeAdminConfigurationTests.cs`) + `84.45%` Coverlet domain line coverage (`87.33%` application coverage).

---

## 1. Problem

PayLink calculates service fees across heterogeneous utility billing models (Student Brief §2.6, `FR-16`, `FR-24`):
- **Electricity & Water (`ElectroCo`, `AquaCo`):** Fixed `2.50 EGP`.
- **Mobile Top-Up (`TopUpNet`):** `1.5%` of bill amount with a minimum floor of `1.00 EGP` (and optional maximum cap for future rules).
- **Internet (`NetCo`):** Tiered (`2.00 EGP` for `<= 200.00 EGP`, `4.00 EGP` for `> 200.00 EGP`).
- **Single-Biller Promotion:** `0.00 EGP` override for one chosen biller within configurable `[StartsAtUtc, EndsAtUtc]` timestamps, reverting automatically after expiry without redeployment.

In our initial `[GREEN]` commit (`2a4918b`), all three pricing formulas lived inside a single `switch (FeeType)` inside `FeeRule.CalculateStandardFee(decimal billAmount)`, while promotion override logic lived separately in `FeeCalculatorService`. Every new pricing rule (e.g., a capped percentage fee or weekend discount rule) forced editing `FeeRule` directly and duplicating exact decimal rounding logic across branches.

---

## 2. Code Before Refactoring (Commit `2a4918b`)

```csharp
// src/Backend/Modules/FeesCommissions/.../Domain/Entities/FeeRule.cs (before Strategy refactoring)
public decimal CalculateStandardFee(decimal billAmount)
{
    if (billAmount <= 0m)
        throw new FeesDomainException("INVALID_BILL_AMOUNT", "Bill amount must be greater than zero.");

    switch (FeeType)
    {
        case FeeType.Fixed:
            return decimal.Round(FixedAmount ?? 0m, 2, MidpointRounding.AwayFromZero);

        case FeeType.Percentage:
            var calculated = decimal.Round(billAmount * (PercentageRate ?? 0m), 2, MidpointRounding.AwayFromZero);
            if (MinimumFee.HasValue && calculated < MinimumFee.Value) calculated = MinimumFee.Value;
            if (MaximumFee.HasValue && calculated > MaximumFee.Value) calculated = MaximumFee.Value;
            return decimal.Round(calculated, 2, MidpointRounding.AwayFromZero);

        case FeeType.Tiered:
            var tier = _tiers.FirstOrDefault(t => t.Matches(billAmount))
                ?? throw new FeesDomainException("NO_MATCHING_FEE_TIER", $"No fee tier matched {billAmount:F2} EGP.");
            return decimal.Round(tier.FeeAmount, 2, MidpointRounding.AwayFromZero);

        default:
            throw new FeesDomainException("UNSUPPORTED_FEE_TYPE", $"Unsupported fee type '{FeeType}'.");
    }
}
```

---

## 3. AI Refactoring Prompt & Summary of Answer

**Prompt (Structured):**
- **Role:** Senior Fintech .NET 10 Engineer applying SOLID Open/Closed design to utility fee pricing.
- **Context:** Refactor `FeeRule.CalculateStandardFee` and `FeeCalculatorService` in `PayLink.Modules.FeesCommissions` into the Strategy pattern so new fee rules can be added as standalone classes without modifying existing calculators.
- **Constraints:** Use C# `decimal` exclusively (zero `float`/`double`) with `MidpointRounding.AwayFromZero` to 2 decimal places (`NFR-7`/`AM-12`); enforce `1.5%` min `1.00 EGP` (mobile), `2.50 EGP` fixed (elec/water), `2.00 / 4.00 EGP` at `200.00 EGP` boundary (internet), and single-biller `0.00 EGP` promotion override; keep all 16 TDD boundary tests passing.
- **Output format:** `IFeeStrategy`, concrete strategy classes, strategy resolver, and updated `FeeCalculatorService`.

**Summary of AI Answer:**
The AI extracted `IFeeStrategy` with `FixedFeeStrategy`, `PercentageFeeStrategy`, and `TieredFeeStrategy`, plus a resolver class. However, the AI used `double` for the percentage rate, called `Math.Round(amount, 2)` without specifying `MidpointRounding.AwayFromZero`, and injected `Promotion?` directly into every concrete strategy constructor.

---

## 4. Human Critique (Defects Caught & Rejected/Fixed)

Auditing the AI output against `NFR-7`, `FR-16`, and our boundary tests (`67.00 EGP * 1.5% = 1.005`, `235.00 EGP * 1.5% = 3.525`) exposed **three defects**:

1. **Wrong Midpoint Rounding Mode (`ToEven` instead of `AwayFromZero` — Fixed):** C#'s default `Math.Round(val, 2)` uses Banker's Rounding (`MidpointRounding.ToEven`). On `67.00 EGP` mobile top-up (`67.00 * 0.015 = 1.005`), `ToEven` rounds *down* to `1.00 EGP`, failing our financial precision spec (`1.01 EGP` under `MidpointRounding.AwayFromZero`). **Fix:** Introduced a single `MoneyRounding.RoundEgp(decimal)` domain helper enforcing `MidpointRounding.AwayFromZero` across every strategy and commission calculation.
2. **`double` Parameter Inside `PercentageFeeStrategy` (Rejected):** Passing `double rate` and casting `(decimal)rate` reintroduces binary floating-point representation drift (e.g., `0.015d`). **Fix:** Enforced pure `decimal` end-to-end across domain constructors, DTOs, and SQL Server `DECIMAL(5,4)` columns.
3. **Duplicated Promotion Logic Across Every Strategy (Fixed):** Passing `Promotion?` into `FixedFeeStrategy`, `PercentageFeeStrategy`, and `TieredFeeStrategy` coupled every pricing rule to promotion expiration logic. **Fix:** Extracted a single composable `PromotionFeeStrategy` decorator wrapping *any* `IFeeStrategy` via `FeeStrategyResolver.ResolveWithOptionalPromotion(...)`, cleanly returning `(EffectiveFee, PromoDiscount)` while keeping base strategies 100% promotion-agnostic.

---

## 5. Final Refactored Code & Repository Mapping (Commit `46d44a0`)

```csharp
// src/Backend/Modules/FeesCommissions/.../Domain/Strategies/PercentageFeeStrategy.cs
public sealed class PercentageFeeStrategy : IFeeStrategy
{
    public decimal PercentageRate { get; }
    public decimal? MinimumFee { get; }
    public decimal? MaximumFee { get; }

    public decimal Calculate(decimal billAmount)
    {
        MoneyRounding.EnsurePositiveBillAmount(billAmount);
        var calculated = MoneyRounding.RoundEgp(billAmount * PercentageRate);

        if (MinimumFee.HasValue && calculated < MinimumFee.Value) calculated = MinimumFee.Value;
        if (MaximumFee.HasValue && calculated > MaximumFee.Value) calculated = MaximumFee.Value;
        return MoneyRounding.RoundEgp(calculated);
    }
}

// src/Backend/Modules/FeesCommissions/.../Domain/Strategies/PromotionFeeStrategy.cs
public sealed class PromotionFeeStrategy(IFeeStrategy innerStrategy, Promotion promotion, DateTimeOffset evaluatedAtUtc) : IFeeStrategy
{
    public decimal Calculate(decimal billAmount)
    {
        var standardFee = innerStrategy.Calculate(billAmount);
        return promotion.IsActiveAt(evaluatedAtUtc)
            ? MoneyRounding.RoundEgp(promotion.ApplyOverride(standardFee))
            : standardFee;
    }

    public (decimal EffectiveFee, decimal PromoDiscount) CalculateWithDiscount(decimal billAmount)
    {
        var standardFee = innerStrategy.Calculate(billAmount);
        if (!promotion.IsActiveAt(evaluatedAtUtc)) return (standardFee, 0.00m);

        var effectiveFee = MoneyRounding.RoundEgp(promotion.ApplyOverride(standardFee));
        return (effectiveFee, MoneyRounding.RoundEgp(Math.Max(0m, standardFee - effectiveFee)));
    }
}
```

### Repository Mapping
- **Domain Strategies & Rounding:** `src/Backend/Modules/FeesCommissions/PayLink.Modules.FeesCommissions.Domain/Strategies/` (`IFeeStrategy.cs`, `FixedFeeStrategy.cs`, `PercentageFeeStrategy.cs`, `TieredFeeStrategy.cs`, `PromotionFeeStrategy.cs`, `FeeStrategyResolver.cs`) & `ValueObjects/MoneyRounding.cs`
- **Application Calculator & Runtime Admin:** `src/Backend/Modules/FeesCommissions/PayLink.Modules.FeesCommissions.Application/Services/` (`FeeCalculatorService.cs`, `FeeAdminConfigurationService.cs`, `CommissionSettlementService.cs`)
- **Tests:** `tests/UnitTests/FeesCommissions/` (`FeeCalculationTests.cs`, `FeeStrategyTests.cs`, `FeeAdminConfigurationTests.cs`, `FeesCommissionsPersistenceModelTests.cs`)
