namespace PayLink.Modules.AccountsWallet.Domain.Entities;

public sealed class AgentProfile
{
    private AgentProfile() { }

    public AgentProfile(Guid accountId, string storeName, decimal commissionRate)
        : this(accountId, $"AGT-{accountId.ToString("N")[..8].ToUpperInvariant()}", storeName, null, commissionRate, true, DateTime.UtcNow)
    {
    }

    public AgentProfile(
        Guid accountId,
        string agentCode,
        string businessName,
        string? storeAddress,
        decimal commissionRate,
        bool commissionEligible,
        DateTime createdAtUtc)
    {
        AccountId = accountId;
        AgentCode = agentCode;
        BusinessName = businessName;
        StoreName = businessName;
        StoreAddress = storeAddress;
        CommissionRate = commissionRate;
        CommissionEligible = commissionEligible;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid AccountId { get; private set; }
    public string AgentCode { get; private set; } = string.Empty;
    public string BusinessName { get; private set; } = string.Empty;
    public string StoreName { get; private set; } = null!;
    public string? StoreAddress { get; private set; }
    public decimal CommissionRate { get; private set; }
    public bool CommissionEligible { get; private set; } = true;
    public DateTime CreatedAtUtc { get; private set; }
    public Account Account { get; private set; } = null!;
}
