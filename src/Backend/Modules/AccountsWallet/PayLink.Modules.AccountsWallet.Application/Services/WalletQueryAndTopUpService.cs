using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.AccountsWallet.Application.Abstractions;
using PayLink.Modules.AccountsWallet.Application.DTOs;
using PayLink.Modules.AccountsWallet.Domain.Entities;
using PayLink.Modules.AccountsWallet.Domain.Exceptions;

namespace PayLink.Modules.AccountsWallet.Application.Services;

public sealed class WalletQueryAndTopUpService(
    IAccountsWalletRepository repository,
    IDateTimeProvider dateTimeProvider,
    IAuditLogger? auditLogger = null)
{
    public async Task<WalletSummaryDto> GetMyWalletSummaryAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        var wallet = await repository.GetWalletByAccountIdAsync(accountId, cancellationToken)
            ?? throw new AccountsWalletDomainException("WALLET_NOT_FOUND", $"No wallet found for account '{accountId}'.");

        var balances = await repository.GetLedgerBalancesAsync(wallet.WalletId, cancellationToken);
        return new WalletSummaryDto(
            wallet.WalletId,
            wallet.AccountId,
            wallet.CurrencyCode,
            wallet.Status.ToString(),
            balances.AvailableBalance,
            balances.HeldBalance,
            balances.AvailableBalance + balances.HeldBalance);
    }

    public async Task<PagedLedgerResponseDto> GetMyLedgerAsync(
        Guid accountId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            throw new AccountsWalletDomainException("INVALID_PAGE", "Page must be at least 1.");
        }

        if (pageSize is < 1 or > 100)
        {
            throw new AccountsWalletDomainException("INVALID_PAGE_SIZE", "Page size must be between 1 and 100.");
        }

        var wallet = await repository.GetWalletByAccountIdAsync(accountId, cancellationToken)
            ?? throw new AccountsWalletDomainException("WALLET_NOT_FOUND", $"No wallet found for account '{accountId}'.");

        var balances = await repository.GetLedgerBalancesAsync(wallet.WalletId, cancellationToken);
        var (items, totalCount) = await repository.GetLedgerPageAsync(wallet.WalletId, page, pageSize, cancellationToken);

        var dtos = items.Select(e => new LedgerEntryDto(
            e.LedgerEntryId,
            e.EntryType.ToString(),
            e.Direction.ToString(),
            e.Amount,
            e.CurrencyCode,
            e.Reference,
            e.Description,
            e.PaymentId,
            e.CreatedAtUtc)).ToList();

        return new PagedLedgerResponseDto(
            dtos,
            page,
            pageSize,
            totalCount,
            balances.AvailableBalance,
            balances.HeldBalance);
    }

    public Task<TopUpResponseDto> TopUpByCardAsync(
        Guid accountId,
        CardTopUpCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var cardSuffix = string.IsNullOrWhiteSpace(command.CardLast4) ? "simulated card" : $"card ****{command.CardLast4.Trim()}";
        return ExecuteTopUpAsync(
            accountId,
            actorAccountId: accountId,
            actorRole: "Customer",
            amount: command.Amount,
            idempotencyKey: command.IdempotencyKey,
            entryType: LedgerEntryType.CardTopUp,
            referencePrefix: $"CARD-{accountId:N}",
            description: $"Simulated card top-up ({cardSuffix})",
            auditAction: "WalletCardTopUp",
            cancellationToken);
    }

    public Task<TopUpResponseDto> AgentCashTopUpAsync(
        Guid targetAccountId,
        Guid agentAccountId,
        AgentCashTopUpCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var receipt = string.IsNullOrWhiteSpace(command.ReceiptReference) ? "cash desk" : command.ReceiptReference.Trim();
        return ExecuteTopUpAsync(
            targetAccountId,
            actorAccountId: agentAccountId,
            actorRole: "Agent",
            amount: command.Amount,
            idempotencyKey: command.IdempotencyKey,
            entryType: LedgerEntryType.AgentCashTopUp,
            referencePrefix: $"AGENT-{targetAccountId:N}",
            description: $"Agent cash top-up ({receipt})",
            auditAction: "WalletAgentCashTopUp",
            cancellationToken);
    }

    private async Task<TopUpResponseDto> ExecuteTopUpAsync(
        Guid targetAccountId,
        Guid actorAccountId,
        string actorRole,
        decimal amount,
        string idempotencyKey,
        LedgerEntryType entryType,
        string referencePrefix,
        string description,
        string auditAction,
        CancellationToken cancellationToken)
    {
        var normalizedAmount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (normalizedAmount <= 0m)
        {
            throw new AccountsWalletDomainException("INVALID_TOPUP_AMOUNT", "Top-up amount must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw new AccountsWalletDomainException("IDEMPOTENCY_KEY_REQUIRED", "Idempotency key is required for wallet top-up.");
        }

        var wallet = await repository.GetWalletByAccountIdAsync(targetAccountId, cancellationToken)
            ?? throw new AccountsWalletDomainException("WALLET_NOT_FOUND", $"No wallet found for account '{targetAccountId}'.");

        if (wallet.Status != WalletStatus.Active)
        {
            throw new AccountsWalletDomainException("WALLET_NOT_ACTIVE", $"Wallet is '{wallet.Status}' and cannot receive top-ups.");
        }

        var reference = $"{referencePrefix}-{idempotencyKey.Trim()}";

        return await repository.ExecuteInLockedWalletTransactionAsync(
            wallet.WalletId,
            async ct =>
            {
                var existing = await repository.GetLedgerEntryByReferenceAsync(reference, ct);
                if (existing is not null)
                {
                    if (existing.Amount != normalizedAmount)
                    {
                        throw new AccountsWalletDomainException(
                            "IDEMPOTENCY_KEY_PAYLOAD_MISMATCH",
                            "Top-up idempotency key was already used with a different amount.");
                    }

                    var currentBalances = await repository.GetLedgerBalancesAsync(wallet.WalletId, ct);
                    return new TopUpResponseDto(
                        wallet.WalletId,
                        existing.LedgerEntryId,
                        existing.Amount,
                        currentBalances.AvailableBalance,
                        currentBalances.HeldBalance,
                        existing.Reference,
                        IsIdempotentReplay: true);
                }

                var nowUtc = dateTimeProvider.UtcNow;
                var entry = new LedgerEntry(
                    Guid.NewGuid(),
                    wallet.WalletId,
                    entryType,
                    LedgerDirection.Credit,
                    normalizedAmount,
                    reference,
                    nowUtc.UtcDateTime,
                    wallet.CurrencyCode,
                    description);

                await repository.AddLedgerEntryAsync(entry, ct);
                await repository.SaveChangesAsync(ct);

                if (auditLogger is not null)
                {
                    await auditLogger.LogAsync(
                        new AuditEntry(
                            actorAccountId,
                            actorRole,
                            auditAction,
                            "Wallet",
                            wallet.WalletId.ToString(),
                            null,
                            $"{{\"amount\":{normalizedAmount:F2},\"reference\":\"{reference}\"}}",
                            nowUtc),
                        ct);
                }

                var updatedBalances = await repository.GetLedgerBalancesAsync(wallet.WalletId, ct);
                return new TopUpResponseDto(
                    wallet.WalletId,
                    entry.LedgerEntryId,
                    entry.Amount,
                    updatedBalances.AvailableBalance,
                    updatedBalances.HeldBalance,
                    entry.Reference,
                    IsIdempotentReplay: false);
            },
            cancellationToken);
    }
}
