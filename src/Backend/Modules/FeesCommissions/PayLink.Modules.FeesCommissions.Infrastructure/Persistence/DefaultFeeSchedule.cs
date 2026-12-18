using PayLink.Modules.FeesCommissions.Domain.Entities;

namespace PayLink.Modules.FeesCommissions.Infrastructure.Persistence;

/// <summary>
/// Provides default Section 2.6 fee schedules for seeding and initial configuration.
/// </summary>
public static class DefaultFeeSchedule
{
    public static IReadOnlyList<FeeRule> CreateDefaultRules(DateTimeOffset effectiveFromUtc) =>
    [
        FeeRule.CreateFixed("ELECTROCO", "ElectroCo Electricity Fixed Fee", 2.50m, effectiveFromUtc),
        FeeRule.CreateFixed("AQUACO", "AquaCo Water Fixed Fee", 2.50m, effectiveFromUtc),
        FeeRule.CreatePercentage("TOPUPNET", "TopUpNet Mobile Top-Up Fee", 0.015m, 1.00m, null, effectiveFromUtc),
        FeeRule.CreateTiered(
            "NETCO",
            "NetCo Internet Tiered Fee",
            [(0.01m, 200.00m, 2.00m), (200.01m, null, 4.00m)],
            effectiveFromUtc)
    ];
}
