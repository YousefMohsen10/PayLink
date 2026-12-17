namespace PayLink.Modules.AccountsWallet.Application.DTOs;

public sealed record RegisterAccountCommand(
    string FullName,
    string Email,
    string? PhoneNumber,
    string Password,
    string Role = "Customer",
    string? StoreName = null,
    string? StoreAddress = null);

public sealed record LoginCommand(string Email, string Password);

public sealed record AuthTokenResponseDto(
    Guid AccountId,
    string Email,
    string FullName,
    string Role,
    string VerificationTier,
    string AccessToken,
    DateTimeOffset ExpiresAtUtc);

public sealed record AccountSummaryDto(
    Guid AccountId,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Role,
    string VerificationTier,
    string Status,
    DateTime CreatedAtUtc);

public sealed record WalletSummaryDto(
    Guid WalletId,
    Guid AccountId,
    string CurrencyCode,
    string Status,
    decimal AvailableBalance,
    decimal HeldBalance,
    decimal TotalBalance);

public sealed record LedgerEntryDto(
    Guid LedgerEntryId,
    string EntryType,
    string Direction,
    decimal Amount,
    string CurrencyCode,
    string Reference,
    string Description,
    Guid? PaymentId,
    DateTime CreatedAtUtc);

public sealed record PagedLedgerResponseDto(
    IReadOnlyList<LedgerEntryDto> Items,
    int Page,
    int PageSize,
    int TotalCount,
    decimal AvailableBalance,
    decimal HeldBalance);

public sealed record CardTopUpCommand(
    decimal Amount,
    string IdempotencyKey,
    string? CardLast4 = null);

public sealed record AgentCashTopUpCommand(
    decimal Amount,
    string IdempotencyKey,
    string? ReceiptReference = null);

public sealed record TopUpResponseDto(
    Guid WalletId,
    Guid LedgerEntryId,
    decimal Amount,
    decimal AvailableBalance,
    decimal HeldBalance,
    string Reference,
    bool IsIdempotentReplay);
