using System.Security.Cryptography;
using System.Text;
using PayLink.Modules.PaymentProcessing.Domain.Exceptions;

namespace PayLink.Modules.PaymentProcessing.Domain.Entities;

public sealed class IdempotencyRecord
{
    public static readonly TimeSpan DefaultRetention = TimeSpan.FromHours(24);

    public Guid IdempotencyRecordId { get; private set; }
    public Guid AccountId { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public string Operation { get; private set; } = string.Empty;
    public Guid? PaymentId { get; private set; }
    public string RequestHash { get; private set; } = string.Empty;
    public int? ResponseStatusCode { get; private set; }
    public string? ResponseBody { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }

    private IdempotencyRecord()
    {
    }

    public IdempotencyRecord(
        Guid accountId,
        string idempotencyKey,
        string operation,
        string requestHash,
        DateTimeOffset createdAtUtc,
        TimeSpan? retentionWindow = null)
    {
        if (accountId == Guid.Empty)
        {
            throw new PaymentDomainException("INVALID_ACCOUNT_ID", "Account ID is required for idempotency scoping.");
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw new PaymentDomainException("IDEMPOTENCY_KEY_REQUIRED", "Idempotency-Key header is required.");
        }

        if (string.IsNullOrWhiteSpace(requestHash) || requestHash.Length != 64)
        {
            throw new PaymentDomainException("INVALID_REQUEST_HASH", "Request hash must be a 64-character SHA-256 hex digest.");
        }

        IdempotencyRecordId = Guid.NewGuid();
        AccountId = accountId;
        IdempotencyKey = idempotencyKey.Trim();
        Operation = string.IsNullOrWhiteSpace(operation) ? "POST /api/payments" : operation.Trim();
        RequestHash = requestHash;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = createdAtUtc.Add(retentionWindow ?? DefaultRetention);
    }

    public static string ComputeRequestHash(string canonicalPayload)
    {
        ArgumentNullException.ThrowIfNull(canonicalPayload);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(canonicalPayload));
        return Convert.ToHexStringLower(bytes);
    }

    public bool MatchesRequest(string requestHash) =>
        string.Equals(RequestHash, requestHash, StringComparison.OrdinalIgnoreCase);

    public bool IsExpired(DateTimeOffset utcNow) => utcNow >= ExpiresAtUtc;

    public void RecordResponse(Guid? paymentId, int statusCode, string responseBody)
    {
        PaymentId = paymentId;
        ResponseStatusCode = statusCode;
        ResponseBody = responseBody;
    }
}
