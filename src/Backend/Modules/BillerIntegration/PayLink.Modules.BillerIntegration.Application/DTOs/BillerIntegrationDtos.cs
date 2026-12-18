using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;

namespace PayLink.Modules.BillerIntegration.Application.DTOs;

public sealed record TopUpNetCallbackCommand(string PaymentReference, string CallbackId, string Status, string? BillerReference, string? Reason, string RawPayload, string Signature);
public sealed record CallbackProcessingResult(bool Accepted, bool IsDuplicate, bool SignatureValid, BillerPaymentStatus? Outcome, string? ErrorCode = null, string? ErrorMessage = null);
public sealed record RetryExecutionResult(string PaymentReference, int AttemptNumber, BillerPaymentStatus Outcome, string? BillerReference, string? Reason);
