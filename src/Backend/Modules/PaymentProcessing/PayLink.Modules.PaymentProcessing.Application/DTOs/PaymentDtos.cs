namespace PayLink.Modules.PaymentProcessing.Application.DTOs;

public sealed record BillInquiryCommand(
    string BillerCode,
    string ServiceCode,
    IReadOnlyDictionary<string, string> Inputs,
    decimal? BillAmount = null);

public sealed record BillInquiryResponseDto(
    string BillerCode,
    string ServiceCode,
    decimal BillAmount,
    decimal ServiceFee,
    decimal PromoDiscount,
    bool PromotionApplied,
    decimal TotalAmount,
    string CurrencyCode,
    string? CustomerName,
    string? BillerReference);

public sealed record PayBillCommand(
    string BillerCode,
    string ServiceCode,
    decimal BillAmount,
    IReadOnlyDictionary<string, string> Inputs,
    decimal? ExpectedBillAmount = null);

public sealed record PaymentResponseDto(
    Guid PaymentId,
    string PaymentReference,
    string BillerCode,
    string ServiceCode,
    string State,
    decimal BillAmount,
    decimal ServiceFee,
    decimal DiscountAmount,
    decimal TotalAmount,
    decimal AgentCommission,
    string CurrencyCode,
    bool ExternalAckReceived,
    string? BillerTransactionReference,
    string? FailureReason,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc);

public sealed record PayBillExecutionResult(
    int HttpStatusCode,
    bool IsIdempotentReplay,
    PaymentResponseDto? Payment = null,
    string? ErrorCode = null,
    string? ErrorMessage = null);

public sealed record PaymentHistoryItemDto(
    Guid HistoryId,
    string? PreviousState,
    string NewState,
    string Reason,
    Guid? ActorId,
    string ActorType,
    DateTimeOffset ChangedAtUtc);

public sealed record RefundRequestDto(
    Guid RefundRequestId,
    Guid PaymentId,
    Guid RequestedByAccountId,
    Guid? ReviewedByAccountId,
    decimal Amount,
    string CurrencyCode,
    string Reason,
    string? ReviewNote,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ProcessedAtUtc);

public sealed record SupportPaymentTimelineDto(
    PaymentResponseDto Payment,
    IReadOnlyList<PaymentHistoryItemDto> StateHistory,
    IReadOnlyList<RefundRequestDto> RefundRequests);
