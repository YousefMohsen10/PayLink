namespace PayLink.Modules.AccountsWallet.Domain.Entities;

public sealed class AgentProfile
{
    private AgentProfile() { }

    public AgentProfile(Guid accountId, string storeName, decimal commissionRate)
    {
        AccountId = accountId;
        StoreName = storeName;
        CommissionRate = commissionRate;
    }

    public Guid AccountId { get; private set; }
    public string StoreName { get; private set; } = null!;
    public string? StoreAddress { get; private set; }
    public decimal CommissionRate { get; private set; }
    public Account Account { get; private set; } = null!;
}
