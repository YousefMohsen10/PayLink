using PayLink.BuildingBlocks.Application.Contracts;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.Modules.AccountsWallet.Application.Abstractions;

namespace PayLink.Modules.AccountsWallet.Application.Services;

public sealed class WalletOperationsService(
    IAccountsWalletRepository repository,
    IDateTimeProvider dateTimeProvider) : IWalletOperations
{
    public Task<WalletBalances> GetBalancesAsync(Guid accountId, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<OperationResult<WalletHoldResult>> PlaceHoldAsync(
        WalletHoldRequest request,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<OperationResult> CaptureHoldAsync(Guid paymentId, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<OperationResult> CaptureHoldAsync(
        Guid paymentId,
        decimal serviceFee,
        Guid? agentId = null,
        decimal? agentCommission = null,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<OperationResult> ReleaseHoldAsync(Guid paymentId, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<OperationResult> CreditRefundAsync(
        WalletRefundRequest request,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<OperationResult> CreditCommissionAsync(
        WalletCommissionRequest request,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
