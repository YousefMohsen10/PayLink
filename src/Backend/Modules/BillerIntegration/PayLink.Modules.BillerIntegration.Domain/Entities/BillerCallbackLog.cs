namespace PayLink.Modules.BillerIntegration.Domain.Entities;

public sealed class BillerCallbackLog
{
    private BillerCallbackLog() { }

    public BillerCallbackLog(
        Guid billerCallbackLogId,
        string billerCode,
        string paymentReference,
        string externalCallbackId,
        string outcome,
        string payloadHash,
        bool isDuplicate,
        bool signatureValid,
        string rawPayload,
        DateTime receivedAtUtc)
    {
        BillerCallbackLogId = billerCallbackLogId;
        BillerCode = billerCode;
        PaymentReference = paymentReference;
        ExternalCallbackId = externalCallbackId;
        Outcome = outcome;
        PayloadHash = payloadHash;
        IsDuplicate = isDuplicate;
        SignatureValid = signatureValid;
        RawPayload = rawPayload;
        ReceivedAtUtc = receivedAtUtc;
    }

    public Guid BillerCallbackLogId { get; private set; }
    public string BillerCode { get; private set; } = null!;
    public string PaymentReference { get; private set; } = null!;
    public string ExternalCallbackId { get; private set; } = null!;
    public string Outcome { get; private set; } = null!;
    public string PayloadHash { get; private set; } = null!;
    public bool IsDuplicate { get; private set; }
    public bool SignatureValid { get; private set; }
    public string RawPayload { get; private set; } = null!;
    public DateTime ReceivedAtUtc { get; private set; }
}
