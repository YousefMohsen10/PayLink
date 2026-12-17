using PayLink.Modules.PaymentProcessing.Domain.Enums;
using PayLink.Modules.PaymentProcessing.Domain.Exceptions;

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

    public bool IsTerminal => State is PaymentState.Completed or PaymentState.Rejected or PaymentState.Refunded;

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
    {
        if (payerAccountId == Guid.Empty)
        {
            throw new PaymentDomainException("INVALID_ACCOUNT_ID", "Payer account ID is required.");
        }

        if (billAmount <= 0m)
        {
            throw new PaymentDomainException("INVALID_BILL_AMOUNT", "Bill amount must be greater than zero.");
        }

        if (serviceFee < 0m || discountAmount < 0m || agentCommission < 0m)
        {
            throw new PaymentDomainException("INVALID_MONETARY_AMOUNT", "Fees, discounts, and commissions cannot be negative.");
        }

        var normalizedBill = decimal.Round(billAmount, 2, MidpointRounding.AwayFromZero);
        var normalizedFee = decimal.Round(serviceFee, 2, MidpointRounding.AwayFromZero);
        var normalizedDiscount = decimal.Round(discountAmount, 2, MidpointRounding.AwayFromZero);
        var normalizedCommission = decimal.Round(agentCommission, 2, MidpointRounding.AwayFromZero);

        var payment = new Payment
        {
            PaymentId = Guid.NewGuid(),
            PayerAccountId = payerAccountId,
            AgentAccountId = agentAccountId,
            WalletId = walletId,
            BillerCode = billerCode.Trim().ToUpperInvariant(),
            ServiceCode = serviceCode.Trim().ToUpperInvariant(),
            BillerServiceId = billerServiceId,
            PaymentReference = paymentReference.Trim(),
            BillAmount = normalizedBill,
            ServiceFee = normalizedFee,
            DiscountAmount = normalizedDiscount,
            TotalAmount = decimal.Round(normalizedBill + normalizedFee, 2, MidpointRounding.AwayFromZero),
            AgentCommission = agentAccountId.HasValue ? normalizedCommission : 0.00m,
            CurrencyCode = "EGP",
            State = PaymentState.Initiated,
            CreatedAtUtc = createdAtUtc,
            UpdatedAtUtc = createdAtUtc
        };

        payment._stateHistory.Add(new PaymentStateHistory(
            payment.PaymentId,
            null,
            PaymentState.Initiated,
            "Payment initiated",
            payerAccountId,
            agentAccountId.HasValue ? "Agent" : "Customer",
            createdAtUtc));

        return payment;
    }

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

    public void HoldFunds(DateTimeOffset changedAtUtc, string reason = "Wallet hold placed", Guid? actorId = null, string actorType = "SYSTEM")
    {
        if (State != PaymentState.Initiated)
        {
            throw new InvalidPaymentTransitionException(State, PaymentState.FundsHeld);
        }

        ApplyTransition(PaymentState.FundsHeld, reason, actorId, actorType, changedAtUtc);
    }

    public void Reject(string reason, DateTimeOffset changedAtUtc, Guid? actorId = null, string actorType = "SYSTEM")
    {
        if (State != PaymentState.Initiated)
        {
            throw new InvalidPaymentTransitionException(State, PaymentState.Rejected);
        }

        FailureReason = reason;
        ApplyTransition(PaymentState.Rejected, reason, actorId, actorType, changedAtUtc);
    }

    public void SendToBiller(DateTimeOffset changedAtUtc, string reason = "Dispatched to biller", Guid? actorId = null, string actorType = "SYSTEM")
    {
        if (State != PaymentState.FundsHeld)
        {
            throw new InvalidPaymentTransitionException(State, PaymentState.SentToBiller);
        }

        ApplyTransition(PaymentState.SentToBiller, reason, actorId, actorType, changedAtUtc);
    }

    public void RecordExternalAck(string? billerReference, DateTimeOffset updatedAtUtc)
    {
        if (State != PaymentState.SentToBiller)
        {
            throw new PaymentDomainException(
                "INVALID_ACK_STATE",
                $"External async acknowledgement can only be recorded in SentToBiller state (current state: '{State}').");
        }

        ExternalAckReceived = true;
        if (!string.IsNullOrWhiteSpace(billerReference))
        {
            BillerTransactionReference = billerReference.Trim();
        }

        UpdatedAtUtc = updatedAtUtc;
    }

    public void Complete(string? billerReference, DateTimeOffset completedAtUtc, string reason = "Biller confirmed payment", Guid? actorId = null, string actorType = "SYSTEM")
    {
        if (State is not (PaymentState.SentToBiller or PaymentState.Unknown))
        {
            throw new InvalidPaymentTransitionException(State, PaymentState.Completed);
        }

        if (!string.IsNullOrWhiteSpace(billerReference))
        {
            BillerTransactionReference = billerReference.Trim();
        }

        CompletedAtUtc = completedAtUtc;
        ApplyTransition(PaymentState.Completed, reason, actorId, actorType, completedAtUtc);
    }

    public void Fail(string reason, DateTimeOffset changedAtUtc, Guid? actorId = null, string actorType = "SYSTEM")
    {
        if (State is not (PaymentState.SentToBiller or PaymentState.Unknown))
        {
            throw new InvalidPaymentTransitionException(State, PaymentState.Failed);
        }

        FailureReason = reason;
        ApplyTransition(PaymentState.Failed, reason, actorId, actorType, changedAtUtc);
    }

    public void MarkUnknown(string reason, DateTimeOffset changedAtUtc, Guid? actorId = null, string actorType = "SYSTEM")
    {
        if (State != PaymentState.SentToBiller)
        {
            throw new InvalidPaymentTransitionException(State, PaymentState.Unknown);
        }

        FailureReason = reason;
        ApplyTransition(PaymentState.Unknown, reason, actorId, actorType, changedAtUtc);
    }

    public void IncrementRetryCount(DateTimeOffset updatedAtUtc)
    {
        if (State != PaymentState.Unknown)
        {
            throw new PaymentDomainException("INVALID_RETRY_STATE", "Retry count can only be incremented while payment is in Unknown state.");
        }

        RetryCount++;
        UpdatedAtUtc = updatedAtUtc;
    }

    public void Refund(DateTimeOffset changedAtUtc, string reason = "Held funds released back to wallet", Guid? actorId = null, string actorType = "SYSTEM")
    {
        if (State != PaymentState.Failed)
        {
            throw new InvalidPaymentTransitionException(
                State,
                PaymentState.Refunded,
                State == PaymentState.Unknown
                    ? "Payments in Unknown state can never be auto-refunded directly; confirm failure first (Unknown -> Failed -> Refunded)."
                    : null);
        }

        ApplyTransition(PaymentState.Refunded, reason, actorId, actorType, changedAtUtc);
    }

    private void ApplyTransition(
        PaymentState nextState,
        string reason,
        Guid? actorId,
        string actorType,
        DateTimeOffset changedAtUtc)
    {
        var previous = State;
        State = nextState;
        UpdatedAtUtc = changedAtUtc;
        _stateHistory.Add(new PaymentStateHistory(PaymentId, previous, nextState, reason, actorId, actorType, changedAtUtc));
    }
}
