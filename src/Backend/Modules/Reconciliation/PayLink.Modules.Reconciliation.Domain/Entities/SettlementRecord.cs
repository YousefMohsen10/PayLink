namespace PayLink.Modules.Reconciliation.Domain.Entities;

public sealed record SettlementRecord(
    string BillerCode,
    string PaymentReference,
    decimal Amount,
    DateTimeOffset SettledAtUtc,
    string Status,
    string CurrencyCode = "EGP");
