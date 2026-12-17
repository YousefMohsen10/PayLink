using PayLink.BuildingBlocks.Application.Contracts;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.Modules.AccountsWallet.Application.Abstractions;
using PayLink.Modules.AccountsWallet.Domain.Entities;

namespace PayLink.Modules.AccountsWallet.Application.Services;

public sealed class WalletOperationsService(
    IAccountsWalletRepository repository,
    IDateTimeProvider dateTimeProvider) : IWalletOperations
{
    public async Task<WalletBalances> GetBalancesAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        var wallet = await repository.GetWalletByAccountIdAsync(accountId, cancellationToken);
        if (wallet is null)
        {
            return new WalletBalances(0m, 0m);
        }

        return await repository.GetLedgerBalancesAsync(wallet.WalletId, cancellationToken);
    }

    public async Task<OperationResult<WalletHoldResult>> PlaceHoldAsync(
        WalletHoldRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var amount = decimal.Round(request.Amount, 2, MidpointRounding.AwayFromZero);
        if (amount <= 0m)
        {
            return OperationResult<WalletHoldResult>.Failure("INVALID_HOLD_AMOUNT", "Hold amount must be greater than zero.");
        }

        var wallet = await repository.GetWalletByAccountIdAsync(request.AccountId, cancellationToken);
        if (wallet is null)
        {
            return OperationResult<WalletHoldResult>.Failure("WALLET_NOT_FOUND", $"No wallet found for account '{request.AccountId}'.");
        }

        if (wallet.Status != WalletStatus.Active)
        {
            return OperationResult<WalletHoldResult>.Failure("WALLET_NOT_ACTIVE", $"Wallet is '{wallet.Status}' and cannot place holds.");
        }

        return await repository.ExecuteInLockedWalletTransactionAsync(
            wallet.WalletId,
            async ct =>
            {
                var existingHold = await repository.GetHoldByPaymentIdAsync(request.PaymentId, ct);
                var balances = await repository.GetLedgerBalancesAsync(wallet.WalletId, ct);

                if (existingHold is not null)
                {
                    return existingHold.Status == WalletHoldStatus.Active
                        ? OperationResult<WalletHoldResult>.Success(new WalletHoldResult(existingHold.WalletHoldId, balances.AvailableBalance, balances.HeldBalance))
                        : OperationResult<WalletHoldResult>.Failure("HOLD_ALREADY_RESOLVED", $"Hold for payment '{request.PaymentId}' is already '{existingHold.Status}'.");
                }

                if (balances.AvailableBalance < amount)
                {
                    return OperationResult<WalletHoldResult>.Failure(
                        "INSUFFICIENT_FUNDS",
                        $"Available balance {balances.AvailableBalance:F2} EGP is less than required {amount:F2} EGP.");
                }

                var nowUtc = dateTimeProvider.UtcNow.UtcDateTime;
                var hold = new WalletHold(Guid.NewGuid(), wallet.WalletId, request.PaymentId, amount, nowUtc, wallet.CurrencyCode);
                var entry = new LedgerEntry(
                    Guid.NewGuid(),
                    wallet.WalletId,
                    LedgerEntryType.PaymentHold,
                    LedgerDirection.Debit,
                    amount,
                    $"HOLD-{request.PaymentId:N}",
                    nowUtc,
                    wallet.CurrencyCode,
                    $"Funds reserved for payment {request.PaymentId:N}",
                    paymentId: request.PaymentId,
                    walletHoldId: hold.WalletHoldId);

                await repository.AddHoldAsync(hold, ct);
                await repository.AddLedgerEntryAsync(entry, ct);
                await repository.SaveChangesAsync(ct);

                var updated = await repository.GetLedgerBalancesAsync(wallet.WalletId, ct);
                return OperationResult<WalletHoldResult>.Success(new WalletHoldResult(hold.WalletHoldId, updated.AvailableBalance, updated.HeldBalance));
            },
            cancellationToken);
    }

    public Task<OperationResult> CaptureHoldAsync(Guid paymentId, CancellationToken cancellationToken = default)
        => CaptureHoldAsync(paymentId, 0m, null, null, cancellationToken);

    public async Task<OperationResult> CaptureHoldAsync(
        Guid paymentId,
        decimal serviceFee,
        Guid? agentId = null,
        decimal? agentCommission = null,
        CancellationToken cancellationToken = default)
    {
        var hold = await repository.GetHoldByPaymentIdAsync(paymentId, cancellationToken);
        if (hold is null)
        {
            return OperationResult.Failure("HOLD_NOT_FOUND", $"No wallet hold found for payment '{paymentId}'.");
        }

        var captureResult = await repository.ExecuteInLockedWalletTransactionAsync(
            hold.WalletId,
            async ct =>
            {
                var currentHold = await repository.GetHoldByPaymentIdAsync(paymentId, ct);
                if (currentHold is null)
                {
                    return OperationResult.Failure("HOLD_NOT_FOUND", $"No wallet hold found for payment '{paymentId}'.");
                }

                if (currentHold.Status == WalletHoldStatus.Captured)
                {
                    return OperationResult.Success();
                }

                if (currentHold.Status != WalletHoldStatus.Active)
                {
                    return OperationResult.Failure("HOLD_ALREADY_RELEASED", $"Hold for payment '{paymentId}' was already released.");
                }

                var nowUtc = dateTimeProvider.UtcNow.UtcDateTime;
                currentHold.MarkCaptured(nowUtc);

                var captureEntry = new LedgerEntry(
                    Guid.NewGuid(),
                    currentHold.WalletId,
                    LedgerEntryType.PaymentCapture,
                    LedgerDirection.Debit,
                    currentHold.Amount,
                    $"CAP-{paymentId:N}",
                    nowUtc,
                    currentHold.CurrencyCode,
                    $"Captured payment hold {paymentId:N}",
                    paymentId: paymentId,
                    walletHoldId: currentHold.WalletHoldId);

                await repository.AddLedgerEntryAsync(captureEntry, ct);
                await repository.SaveChangesAsync(ct);

                return OperationResult.Success();
            },
            cancellationToken);

        if (captureResult.Succeeded && agentId.HasValue && agentCommission.HasValue && agentCommission.Value > 0m)
        {
            await CreditCommissionAsync(
                new WalletCommissionRequest(paymentId, agentId.Value, agentCommission.Value, $"PAY-{paymentId:N}"),
                cancellationToken);
        }

        return captureResult;
    }

    public async Task<OperationResult> ReleaseHoldAsync(Guid paymentId, CancellationToken cancellationToken = default)
    {
        var hold = await repository.GetHoldByPaymentIdAsync(paymentId, cancellationToken);
        if (hold is null)
        {
            return OperationResult.Failure("HOLD_NOT_FOUND", $"No wallet hold found for payment '{paymentId}'.");
        }

        return await repository.ExecuteInLockedWalletTransactionAsync(
            hold.WalletId,
            async ct =>
            {
                var currentHold = await repository.GetHoldByPaymentIdAsync(paymentId, ct);
                if (currentHold is null)
                {
                    return OperationResult.Failure("HOLD_NOT_FOUND", $"No wallet hold found for payment '{paymentId}'.");
                }

                if (currentHold.Status == WalletHoldStatus.Released)
                {
                    return OperationResult.Success();
                }

                if (currentHold.Status != WalletHoldStatus.Active)
                {
                    return OperationResult.Failure("HOLD_ALREADY_CAPTURED", $"Hold for payment '{paymentId}' was already captured.");
                }

                var nowUtc = dateTimeProvider.UtcNow.UtcDateTime;
                currentHold.MarkReleased(nowUtc);

                var releaseEntry = new LedgerEntry(
                    Guid.NewGuid(),
                    currentHold.WalletId,
                    LedgerEntryType.HoldRelease,
                    LedgerDirection.Credit,
                    currentHold.Amount,
                    $"REL-{paymentId:N}",
                    nowUtc,
                    currentHold.CurrencyCode,
                    $"Released payment hold {paymentId:N}",
                    paymentId: paymentId,
                    walletHoldId: currentHold.WalletHoldId);

                await repository.AddLedgerEntryAsync(releaseEntry, ct);
                await repository.SaveChangesAsync(ct);

                return OperationResult.Success();
            },
            cancellationToken);
    }

    public async Task<OperationResult> CreditRefundAsync(
        WalletRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var amount = decimal.Round(request.Amount, 2, MidpointRounding.AwayFromZero);
        if (amount <= 0m)
        {
            return OperationResult.Failure("INVALID_REFUND_AMOUNT", "Refund amount must be greater than zero.");
        }

        var wallet = await repository.GetWalletByAccountIdAsync(request.AccountId, cancellationToken);
        if (wallet is null)
        {
            return OperationResult.Failure("WALLET_NOT_FOUND", $"No wallet found for account '{request.AccountId}'.");
        }

        var reference = $"REF-{request.RefundRequestId:N}";
        return await repository.ExecuteInLockedWalletTransactionAsync(
            wallet.WalletId,
            async ct =>
            {
                var existing = await repository.GetLedgerEntryByReferenceAsync(reference, ct);
                if (existing is not null)
                {
                    return OperationResult.Success();
                }

                var nowUtc = dateTimeProvider.UtcNow.UtcDateTime;
                var entry = new LedgerEntry(
                    Guid.NewGuid(),
                    wallet.WalletId,
                    LedgerEntryType.RefundCompensation,
                    LedgerDirection.Credit,
                    amount,
                    reference,
                    nowUtc,
                    wallet.CurrencyCode,
                    string.IsNullOrWhiteSpace(request.Reason) ? "Post-completion refund compensation" : request.Reason.Trim(),
                    refundRequestId: request.RefundRequestId);

                await repository.AddLedgerEntryAsync(entry, ct);
                await repository.SaveChangesAsync(ct);

                return OperationResult.Success();
            },
            cancellationToken);
    }

    public async Task<OperationResult> CreditCommissionAsync(
        WalletCommissionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var amount = decimal.Round(request.CommissionAmount, 2, MidpointRounding.AwayFromZero);
        if (amount <= 0m)
        {
            return OperationResult.Success();
        }

        var wallet = await repository.GetWalletByAccountIdAsync(request.AgentAccountId, cancellationToken);
        if (wallet is null)
        {
            return OperationResult.Failure("WALLET_NOT_FOUND", $"No wallet found for agent account '{request.AgentAccountId}'.");
        }

        var reference = $"COMM-{request.PaymentId:N}";
        return await repository.ExecuteInLockedWalletTransactionAsync(
            wallet.WalletId,
            async ct =>
            {
                var existing = await repository.GetLedgerEntryByReferenceAsync(reference, ct);
                if (existing is not null)
                {
                    return OperationResult.Success();
                }

                var nowUtc = dateTimeProvider.UtcNow.UtcDateTime;
                var entry = new LedgerEntry(
                    Guid.NewGuid(),
                    wallet.WalletId,
                    LedgerEntryType.AgentCommission,
                    LedgerDirection.Credit,
                    amount,
                    reference,
                    nowUtc,
                    wallet.CurrencyCode,
                    $"Agent commission for payment {request.PaymentReference}",
                    paymentId: request.PaymentId);

                await repository.AddLedgerEntryAsync(entry, ct);
                await repository.SaveChangesAsync(ct);

                return OperationResult.Success();
            },
            cancellationToken);
    }
}
