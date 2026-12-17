using PayLink.BuildingBlocks.Application.Contracts;

namespace PayLink.BuildingBlocks.Application.Contracts.Wallet;

/// <summary>
/// Public contract used by other modules to perform wallet operations.
/// The AccountsWallet module owns the implementation and its ledger rules.
/// </summary>
public interface IWalletOperations
{
    Task<WalletBalances> GetBalancesAsync(Guid accountId, CancellationToken cancellationToken = default);

    Task<OperationResult<WalletHoldResult>> PlaceHoldAsync(
        WalletHoldRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult> CaptureHoldAsync(Guid paymentId, CancellationToken cancellationToken = default);

    Task<OperationResult> CaptureHoldAsync(
        Guid paymentId,
        decimal serviceFee,
        Guid? agentId = null,
        decimal? agentCommission = null,
        CancellationToken cancellationToken = default)
        => CaptureHoldAsync(paymentId, cancellationToken);

    Task<OperationResult> ReleaseHoldAsync(Guid paymentId, CancellationToken cancellationToken = default);

    Task<OperationResult> CreditRefundAsync(
        WalletRefundRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult> CreditCommissionAsync(
        WalletCommissionRequest request,
        CancellationToken cancellationToken = default)
        => Task.FromResult(OperationResult.Success());
}

public sealed record WalletBalances(decimal AvailableBalance, decimal HeldBalance);

public sealed record WalletHoldRequest(Guid AccountId, Guid PaymentId, decimal Amount);

public sealed record WalletHoldResult(Guid HoldId, decimal AvailableBalance, decimal HeldBalance);

public sealed record WalletRefundRequest(Guid RefundRequestId, Guid AccountId, decimal Amount, string Reason);

public sealed record WalletCommissionRequest(
    Guid PaymentId,
    Guid AgentAccountId,
    decimal CommissionAmount,
    string PaymentReference);
