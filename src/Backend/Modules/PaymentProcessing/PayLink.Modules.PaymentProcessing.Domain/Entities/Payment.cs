using PayLink.Modules.PaymentProcessing.Domain.Enums;

namespace PayLink.Modules.PaymentProcessing.Domain.Entities;

public sealed class Payment
{
    private readonly List<PaymentStateHistory> _stateHistory = [];

    public Guid PaymentId { get; private set; }
    public Guid PayerAccountId { get; private set; }
    public Guid? AgentAccountId { get; private set; }
    public Guid WalletId { get; private set; }
    public string BillerCode { get; private set; } = string.Empty;
    public string ServiceCode { get; private set; } = string.Empty;
    public Guid? BillerServiceId { get; private set; }
    public string PaymentReference { get; private set; } = string.Empty;
    public string? BillerTransactionReference { get; private set; }
    public decimal BillAmount { get; private set; }
    public decimal ServiceFee { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal AgentCommission { get; private set; }
    public string CurrencyCode { get; private set; } = "EGP";
    public PaymentState State { get; private set; }
    public bool ExternalAckReceived { get; private set; }
    public int RetryCount { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? UpdatedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public IReadOnlyCollection<PaymentStateHistory> StateHistory => _stateHistory.AsReadOnly();
    public bool IsTerminal => throw new NotImplementedException();

    private Payment()
    {
    }

    public static Payment Initiate(
        Guid payerAccountId,
        Guid walletId,
        string billerCode,
        string serviceCode,
        string paymentReference,
        decimal billAmount,
        decimal serviceFee,
        decimal discountAmount,
        decimal agentCommission,
        DateTimeOffset createdAtUtc,
        Guid? agentAccountId = null,
        Guid? billerServiceId = null)
        => throw new NotImplementedException();

    public bool CanTransitionTo(PaymentState targetState) => throw new NotImplementedException();

    public void HoldFunds(DateTimeOffset changedAtUtc, string reason = "Wallet hold placed", Guid? actorId = null, string actorType = "SYSTEM")
        => throw new NotImplementedException();

    public void Reject(string reason, DateTimeOffset changedAtUtc, Guid? actorId = null, string actorType = "SYSTEM")
        => throw new NotImplementedException();

    public void SendToBiller(DateTimeOffset changedAtUtc, string reason = "Dispatched to biller", Guid? actorId = null, string actorType = "SYSTEM")
        => throw new NotImplementedException();

    public void RecordExternalAck(string? billerReference, DateTimeOffset updatedAtUtc)
        => throw new NotImplementedException();

    public void Complete(string? billerReference, DateTimeOffset completedAtUtc, string reason = "Biller confirmed payment", Guid? actorId = null, string actorType = "SYSTEM")
        => throw new NotImplementedException();

    public void Fail(string reason, DateTimeOffset changedAtUtc, Guid? actorId = null, string actorType = "SYSTEM")
        => throw new NotImplementedException();

    public void MarkUnknown(string reason, DateTimeOffset changedAtUtc, Guid? actorId = null, string actorType = "SYSTEM")
        => throw new NotImplementedException();

    public void IncrementRetryCount(DateTimeOffset updatedAtUtc)
        => throw new NotImplementedException();

    public void Refund(DateTimeOffset changedAtUtc, string reason = "Held funds released back to wallet", Guid? actorId = null, string actorType = "SYSTEM")
        => throw new NotImplementedException();
}
