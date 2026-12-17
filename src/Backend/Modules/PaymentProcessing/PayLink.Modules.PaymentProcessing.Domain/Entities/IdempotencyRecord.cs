namespace PayLink.Modules.PaymentProcessing.Domain.Entities;

public sealed class IdempotencyRecord
{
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
        throw new NotImplementedException();
    }

    public static string ComputeRequestHash(string canonicalPayload) => throw new NotImplementedException();

    public bool MatchesRequest(string requestHash) => throw new NotImplementedException();

    public bool IsExpired(DateTimeOffset utcNow) => throw new NotImplementedException();

    public void RecordResponse(Guid? paymentId, int statusCode, string responseBody) => throw new NotImplementedException();
}
