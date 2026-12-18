namespace PayLink.Modules.FeesCommissions.Domain.Entities;

public sealed class FeeSystemSetting
{
    public const string DefaultKey = "DEFAULT";

    public string SettingKey { get; private set; } = DefaultKey;
    public decimal AgentCommissionRate { get; private set; } = Commission.DefaultAgentCommissionRate;
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    private FeeSystemSetting()
    {
    }

    public FeeSystemSetting(decimal agentCommissionRate, DateTimeOffset updatedAtUtc)
    {
        SettingKey = DefaultKey;
        AgentCommissionRate = agentCommissionRate;
        UpdatedAtUtc = updatedAtUtc;
    }

    public void UpdateCommissionRate(decimal rate, DateTimeOffset updatedAtUtc)
    {
        AgentCommissionRate = rate;
        UpdatedAtUtc = updatedAtUtc;
    }
}
