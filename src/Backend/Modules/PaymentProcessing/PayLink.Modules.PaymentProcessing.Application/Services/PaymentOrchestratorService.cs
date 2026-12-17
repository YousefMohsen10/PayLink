using System.Globalization;
using System.Text.Json;
using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.BuildingBlocks.Application.Contracts.BillerCatalog;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.BuildingBlocks.Application.Contracts.Events;
using PayLink.BuildingBlocks.Application.Contracts.Fees;
using PayLink.BuildingBlocks.Application.Contracts.Fraud;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.Modules.PaymentProcessing.Application.Abstractions;
using PayLink.Modules.PaymentProcessing.Application.DTOs;
using PayLink.Modules.PaymentProcessing.Domain.Entities;
using PayLink.Modules.PaymentProcessing.Domain.Enums;
using PayLink.Modules.PaymentProcessing.Domain.Exceptions;

namespace PayLink.Modules.PaymentProcessing.Application.Services;

/// <summary>
/// Orchestrates the 9-step PayLink payment workflow with HC-1 idempotency protection and strict §2.5 state transitions.
/// </summary>
public sealed class PaymentOrchestratorService(
    IPaymentRepository repository,
    IBillerCatalog billerCatalog,
    IFeeCalculator feeCalculator,
    IFraudAssessment fraudAssessment,
    IWalletOperations walletOperations,
    IBillerGateway billerGateway,
    IIntegrationEventPublisher eventPublisher,
    IDateTimeProvider dateTimeProvider,
    IAuditLogger? auditLogger = null)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task<BillInquiryResponseDto> InquireBillAsync(
        BillInquiryCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var billerCode = command.BillerCode.Trim().ToUpperInvariant();
        var serviceCode = command.ServiceCode.Trim().ToUpperInvariant();
        var nowUtc = dateTimeProvider.UtcNow;

        var service = await billerCatalog.GetActiveServiceAsync(billerCode, serviceCode, cancellationToken)
            ?? throw new PaymentDomainException("BILLER_DISABLED", $"Biller service '{billerCode}/{serviceCode}' is inactive or does not exist.");

        var validation = await billerCatalog.ValidateInputsAsync(billerCode, serviceCode, command.Inputs, cancellationToken);
        if (!validation.IsValid)
        {
            var detail = string.Join("; ", validation.Errors.Select(e => $"{e.Field}: {e.Message}"));
            throw new PaymentDomainException("INVALID_BILLER_INPUTS", detail);
        }

        decimal billAmount;
        string currencyCode = "EGP";
        string? customerName = null;
        string? billerReference = null;

        if (command.BillAmount.HasValue)
        {
            // User-entered amount preview (e.g., TopUpNet mobile top-up per FR-8 AC 4).
            billAmount = decimal.Round(command.BillAmount.Value, 2, MidpointRounding.AwayFromZero);
        }
        else
        {
            var inquiryResult = await billerGateway.InquireAsync(
                new BillerInquiryRequest(billerCode, serviceCode, command.Inputs),
                cancellationToken);

            if (!inquiryResult.Succeeded || inquiryResult.Value is null)
            {
                throw new PaymentDomainException(
                    inquiryResult.FailureCode ?? "BILL_NOT_FOUND",
                    inquiryResult.FailureMessage ?? "Unable to retrieve bill details from biller.");
            }

            billAmount = decimal.Round(inquiryResult.Value.BillAmount, 2, MidpointRounding.AwayFromZero);
            currencyCode = inquiryResult.Value.Currency;
            customerName = inquiryResult.Value.CustomerName;
            billerReference = inquiryResult.Value.BillerReference;
        }

        if (billAmount < service.MinimumAmount || billAmount > service.MaximumAmount)
        {
            throw new PaymentDomainException(
                "AMOUNT_OUT_OF_BILLER_BOUNDS",
                $"Bill amount {billAmount:F2} EGP is outside configured biller bounds [{service.MinimumAmount:F2}, {service.MaximumAmount:F2}] EGP.");
        }

        var feeQuote = await feeCalculator.CalculateAsync(
            new FeeCalculationRequest(billerCode, billAmount, nowUtc),
            cancellationToken);

        var totalAmount = decimal.Round(billAmount + feeQuote.ServiceFee, 2, MidpointRounding.AwayFromZero);

        return new BillInquiryResponseDto(
            billerCode,
            serviceCode,
            billAmount,
            feeQuote.ServiceFee,
            feeQuote.PromoApplied,
            feeQuote.PromoApplied > 0m,
            totalAmount,
            currencyCode,
            customerName,
            billerReference);
    }

    public async Task<PayBillExecutionResult> PayBillAsync(
        PayBillCommand command,
        Guid payerAccountId,
        string payerRole,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return new PayBillExecutionResult(400, false, ErrorCode: "IDEMPOTENCY_KEY_REQUIRED", ErrorMessage: "Idempotency-Key header is required.");
        }

        var nowUtc = dateTimeProvider.UtcNow;
        var billerCode = command.BillerCode.Trim().ToUpperInvariant();
        var serviceCode = command.ServiceCode.Trim().ToUpperInvariant();
        var normalizedBillAmount = decimal.Round(command.BillAmount, 2, MidpointRounding.AwayFromZero);
        var requestHash = ComputeCanonicalRequestHash(billerCode, serviceCode, normalizedBillAmount, command.Inputs);

        // Step 1: HC-1 Idempotency Guard keyed on (AccountId, IdempotencyKey) + SHA-256 RequestHash
        var existingRecord = await repository.GetIdempotencyRecordAsync(payerAccountId, idempotencyKey.Trim(), cancellationToken);
        if (existingRecord is not null && !existingRecord.IsExpired(nowUtc))
        {
            if (!existingRecord.MatchesRequest(requestHash))
            {
                return new PayBillExecutionResult(
                    409,
                    false,
                    ErrorCode: "IDEMPOTENCY_KEY_PAYLOAD_MISMATCH",
                    ErrorMessage: "Idempotency-Key was already used with a different payment payload.");
            }

            if (existingRecord.PaymentId.HasValue)
            {
                var existingPayment = await repository.GetByIdAsync(existingRecord.PaymentId.Value, cancellationToken);
                if (existingPayment is not null)
                {
                    var replayStatus = existingRecord.ResponseStatusCode ?? DetermineStatusCode(existingPayment.State);
                    return new PayBillExecutionResult(replayStatus, true, MapPayment(existingPayment));
                }
            }

            if (!string.IsNullOrWhiteSpace(existingRecord.ResponseBody) && existingRecord.ResponseStatusCode.HasValue)
            {
                var cached = JsonSerializer.Deserialize<PayBillExecutionResult>(existingRecord.ResponseBody, SerializerOptions);
                if (cached is not null)
                {
                    return cached with { IsIdempotentReplay = true };
                }
            }
        }

        var idempotencyRecord = new IdempotencyRecord(
            payerAccountId,
            idempotencyKey,
            "POST /api/payments",
            requestHash,
            nowUtc);
        await repository.AddIdempotencyRecordAsync(idempotencyRecord, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        // Step 2: Biller Catalog active check & required inputs validation
        var service = await billerCatalog.GetActiveServiceAsync(billerCode, serviceCode, cancellationToken);
        if (service is null)
        {
            return await PersistAndReturnErrorAsync(idempotencyRecord, null, 422, "BILLER_DISABLED", $"Biller service '{billerCode}/{serviceCode}' is disabled or unavailable.", cancellationToken);
        }

        var inputValidation = await billerCatalog.ValidateInputsAsync(billerCode, serviceCode, command.Inputs, cancellationToken);
        if (!inputValidation.IsValid)
        {
            var errors = string.Join("; ", inputValidation.Errors.Select(e => $"{e.Field}: {e.Message}"));
            return await PersistAndReturnErrorAsync(idempotencyRecord, null, 400, "INVALID_BILLER_INPUTS", errors, cancellationToken);
        }

        if (normalizedBillAmount < service.MinimumAmount || normalizedBillAmount > service.MaximumAmount)
        {
            return await PersistAndReturnErrorAsync(
                idempotencyRecord,
                null,
                422,
                "AMOUNT_OUT_OF_BILLER_BOUNDS",
                $"Bill amount {normalizedBillAmount:F2} EGP is outside biller limits [{service.MinimumAmount:F2}, {service.MaximumAmount:F2}] EGP.",
                cancellationToken);
        }

        // AM-12: AquaCo overpayment upfront guard
        if (command.ExpectedBillAmount.HasValue && normalizedBillAmount > decimal.Round(command.ExpectedBillAmount.Value, 2, MidpointRounding.AwayFromZero))
        {
            return await PersistAndReturnErrorAsync(
                idempotencyRecord,
                null,
                422,
                "OVERPAYMENT_NOT_ALLOWED",
                $"Submitted amount {normalizedBillAmount:F2} EGP exceeds billed amount {command.ExpectedBillAmount.Value:F2} EGP.",
                cancellationToken);
        }

        // Step 3: Fee & Commission Calculation (exact decimal)
        var feeQuote = await feeCalculator.CalculateAsync(
            new FeeCalculationRequest(billerCode, normalizedBillAmount, nowUtc),
            cancellationToken);

        var isAgent = string.Equals(payerRole, "Agent", StringComparison.OrdinalIgnoreCase);
        var paymentReference = GeneratePaymentReference(nowUtc);

        // Step 4: Initiate Payment aggregate
        var payment = Payment.Initiate(
            payerAccountId,
            walletId: payerAccountId,
            billerCode,
            serviceCode,
            paymentReference,
            normalizedBillAmount,
            feeQuote.ServiceFee,
            feeQuote.PromoApplied,
            feeQuote.AgentCommission,
            nowUtc,
            agentAccountId: isAgent ? payerAccountId : null);

        await repository.AddPaymentAsync(payment, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        // Step 5: Fraud Checks Chain (bill amount ONLY per AM-01)
        var fraudResult = await fraudAssessment.EvaluateAsync(
            new FraudAssessmentRequest(payerAccountId, payment.BillAmount, nowUtc),
            cancellationToken);

        if (!fraudResult.IsApproved)
        {
            var reasonCode = fraudResult.ReasonCode ?? "FRAUD_REJECTED";
            var message = fraudResult.Message ?? "Payment rejected by fraud controls.";
            payment.Reject($"{reasonCode}: {message}", dateTimeProvider.UtcNow, payerAccountId, "FraudChecks");
            await repository.SaveChangesAsync(cancellationToken);

            var statusCode = string.Equals(reasonCode, "ACCOUNT_BLOCKED", StringComparison.OrdinalIgnoreCase) ? 403 : 422;
            return await PersistAndReturnPaymentAsync(idempotencyRecord, payment, statusCode, reasonCode, message, cancellationToken);
        }

        // Step 6: Atomic Ledger Funds Hold (billAmount + serviceFee)
        var holdResult = await walletOperations.PlaceHoldAsync(
            new WalletHoldRequest(payerAccountId, payment.PaymentId, payment.TotalAmount),
            cancellationToken);

        if (!holdResult.Succeeded)
        {
            var code = holdResult.FailureCode ?? "INSUFFICIENT_FUNDS";
            var msg = holdResult.FailureMessage ?? "Insufficient available funds to place hold.";
            payment.Reject($"{code}: {msg}", dateTimeProvider.UtcNow, payerAccountId, "Wallet");
            await repository.SaveChangesAsync(cancellationToken);

            return await PersistAndReturnPaymentAsync(idempotencyRecord, payment, 422, code, msg, cancellationToken);
        }

        payment.HoldFunds(dateTimeProvider.UtcNow);
        payment.SendToBiller(dateTimeProvider.UtcNow);
        await repository.SaveChangesAsync(cancellationToken);

        // Step 7: External Biller Dispatch
        var billerResult = await billerGateway.PayAsync(
            new BillerPaymentRequest(billerCode, serviceCode, payment.PaymentReference, payment.BillAmount, command.Inputs),
            cancellationToken);

        if (!billerResult.Succeeded || billerResult.Value is null)
        {
            // Transport error / timeout without confirmed refusal -> Unknown (funds stay held, zero auto-refund!)
            payment.MarkUnknown(
                billerResult.FailureMessage ?? "Biller call timed out or returned no definitive outcome.",
                dateTimeProvider.UtcNow,
                actorType: "BillerGateway");
            await repository.SaveChangesAsync(cancellationToken);

            return await PersistAndReturnPaymentAsync(idempotencyRecord, payment, 202, null, null, cancellationToken);
        }

        return billerResult.Value.Status switch
        {
            BillerPaymentStatus.Completed => await CompletePaymentAsync(payment, idempotencyRecord, billerResult.Value.BillerReference, "BillerGateway", cancellationToken),
            BillerPaymentStatus.Accepted => await RecordAsyncAcceptanceAsync(payment, idempotencyRecord, billerResult.Value.BillerReference, cancellationToken),
            BillerPaymentStatus.Unknown => await MarkPaymentUnknownAsync(payment, idempotencyRecord, billerResult.Value.Message ?? "Biller timeout (>10s)", cancellationToken),
            BillerPaymentStatus.Failed => await FailAndReleaseHoldAsync(payment, idempotencyRecord, billerResult.Value.Message ?? "Biller refused payment", "BillerGateway", cancellationToken),
            _ => await MarkPaymentUnknownAsync(payment, idempotencyRecord, "Unrecognized biller outcome", cancellationToken)
        };
    }

    public async Task<PaymentResponseDto> ResolveAsyncOutcomeAsync(
        string paymentReference,
        BillerPaymentStatus outcome,
        string? billerReference,
        string? reason,
        string actorType,
        CancellationToken cancellationToken = default)
    {
        var payment = await repository.GetByReferenceAsync(paymentReference, cancellationToken)
            ?? throw new PaymentDomainException("PAYMENT_NOT_FOUND", $"Payment '{paymentReference}' was not found.");

        // HC-6: Duplicate callbacks or late notifications on already-terminal payments are ignored and audited.
        if (payment.IsTerminal)
        {
            if (auditLogger is not null)
            {
                await auditLogger.LogAsync(
                    new AuditEntry(
                        null,
                        actorType,
                        "DuplicateCallbackIgnored",
                        "Payment",
                        payment.PaymentReference,
                        payment.State.ToString(),
                        $"{{\"ignoredOutcome\":\"{outcome}\",\"reason\":\"{reason}\"}}",
                        dateTimeProvider.UtcNow),
                    cancellationToken);
            }

            return MapPayment(payment);
        }

        if (outcome == BillerPaymentStatus.Completed)
        {
            var result = await CompletePaymentAsync(payment, null, billerReference, actorType, cancellationToken);
            return result.Payment!;
        }

        if (outcome == BillerPaymentStatus.Failed)
        {
            var result = await FailAndReleaseHoldAsync(payment, null, reason ?? "Confirmed failure", actorType, cancellationToken);
            return result.Payment!;
        }

        if (outcome == BillerPaymentStatus.Unknown && payment.State == PaymentState.SentToBiller)
        {
            payment.MarkUnknown(reason ?? "Async callback timeout elapsed", dateTimeProvider.UtcNow, actorType: actorType);
            await repository.SaveChangesAsync(cancellationToken);
        }

        return MapPayment(payment);
    }

    private async Task<PayBillExecutionResult> CompletePaymentAsync(
        Payment payment,
        IdempotencyRecord? idempotencyRecord,
        string? billerReference,
        string actorType,
        CancellationToken cancellationToken)
    {
        var nowUtc = dateTimeProvider.UtcNow;
        payment.Complete(billerReference, nowUtc, "Biller confirmed payment", actorType: actorType);

        var captureResult = await walletOperations.CaptureHoldAsync(payment.PaymentId, cancellationToken);
        if (!captureResult.Succeeded)
        {
            throw new PaymentDomainException(
                captureResult.FailureCode ?? "CAPTURE_HOLD_FAILED",
                captureResult.FailureMessage ?? "Failed to capture held funds for completed payment.");
        }

        await repository.SaveChangesAsync(cancellationToken);

        if (auditLogger is not null)
        {
            await auditLogger.LogAsync(
                new AuditEntry(
                    payment.PayerAccountId,
                    actorType,
                    "PaymentCompleted",
                    "Payment",
                    payment.PaymentReference,
                    null,
                    $"{{\"totalAmount\":{payment.TotalAmount:F2},\"serviceFee\":{payment.ServiceFee:F2},\"agentCommission\":{payment.AgentCommission:F2}}}",
                    nowUtc),
                cancellationToken);
        }

        await PublishNotificationSafelyAsync(
            new PaymentNotificationEvent(
                Guid.NewGuid(),
                nowUtc,
                payment.PaymentId,
                payment.PayerAccountId,
                payment.PaymentReference,
                payment.BillerCode,
                payment.BillAmount,
                payment.ServiceFee,
                payment.TotalAmount,
                PaymentNotificationEventType.Completed),
            cancellationToken);

        return idempotencyRecord is not null
            ? await PersistAndReturnPaymentAsync(idempotencyRecord, payment, 200, null, null, cancellationToken)
            : new PayBillExecutionResult(200, false, MapPayment(payment));
    }

    private async Task<PayBillExecutionResult> RecordAsyncAcceptanceAsync(
        Payment payment,
        IdempotencyRecord idempotencyRecord,
        string? billerReference,
        CancellationToken cancellationToken)
    {
        // AM-11: TopUpNet synchronous "accepted" stays in SentToBiller with ExternalAckReceived = true.
        payment.RecordExternalAck(billerReference, dateTimeProvider.UtcNow);
        await repository.SaveChangesAsync(cancellationToken);

        return await PersistAndReturnPaymentAsync(idempotencyRecord, payment, 202, null, null, cancellationToken);
    }

    private async Task<PayBillExecutionResult> MarkPaymentUnknownAsync(
        Payment payment,
        IdempotencyRecord idempotencyRecord,
        string reason,
        CancellationToken cancellationToken)
    {
        // HC-2: Funds STAY HELD; NEVER auto-refund from Unknown.
        payment.MarkUnknown(reason, dateTimeProvider.UtcNow, actorType: "BillerGateway");
        await repository.SaveChangesAsync(cancellationToken);

        return await PersistAndReturnPaymentAsync(idempotencyRecord, payment, 202, null, null, cancellationToken);
    }

    private async Task<PayBillExecutionResult> FailAndReleaseHoldAsync(
        Payment payment,
        IdempotencyRecord? idempotencyRecord,
        string failureReason,
        string actorType,
        CancellationToken cancellationToken)
    {
        var nowUtc = dateTimeProvider.UtcNow;
        payment.Fail(failureReason, nowUtc, actorType: actorType);

        var releaseResult = await walletOperations.ReleaseHoldAsync(payment.PaymentId, cancellationToken);
        if (releaseResult.Succeeded)
        {
            payment.Refund(dateTimeProvider.UtcNow, "Held funds released back to wallet", actorType: actorType);
            await repository.SaveChangesAsync(cancellationToken);

            if (auditLogger is not null)
            {
                await auditLogger.LogAsync(
                    new AuditEntry(
                        payment.PayerAccountId,
                        actorType,
                        "PaymentRefunded",
                        "Payment",
                        payment.PaymentReference,
                        "Failed",
                        $"{{\"reason\":\"{failureReason}\",\"releasedAmount\":{payment.TotalAmount:F2}}}",
                        dateTimeProvider.UtcNow),
                    cancellationToken);
            }

            await PublishNotificationSafelyAsync(
                new PaymentNotificationEvent(
                    Guid.NewGuid(),
                    dateTimeProvider.UtcNow,
                    payment.PaymentId,
                    payment.PayerAccountId,
                    payment.PaymentReference,
                    payment.BillerCode,
                    payment.BillAmount,
                    payment.ServiceFee,
                    payment.TotalAmount,
                    PaymentNotificationEventType.FailedRefunded,
                    failureReason),
                cancellationToken);
        }
        else
        {
            // Safety invariant: Never transition Failed -> Refunded if HoldRelease did not commit!
            await repository.SaveChangesAsync(cancellationToken);

            if (auditLogger is not null)
            {
                await auditLogger.LogAsync(
                    new AuditEntry(
                        payment.PayerAccountId,
                        "SYSTEM",
                        "HoldReleaseFailed",
                        "Payment",
                        payment.PaymentReference,
                        "Failed",
                        releaseResult.FailureMessage,
                        dateTimeProvider.UtcNow),
                    cancellationToken);
            }
        }

        return idempotencyRecord is not null
            ? await PersistAndReturnPaymentAsync(idempotencyRecord, payment, 422, "BILLER_REFUSED", failureReason, cancellationToken)
            : new PayBillExecutionResult(422, false, MapPayment(payment), "BILLER_REFUSED", failureReason);
    }

    private async Task PublishNotificationSafelyAsync(
        PaymentNotificationEvent notificationEvent,
        CancellationToken cancellationToken)
    {
        try
        {
            await eventPublisher.PublishAsync(notificationEvent, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            // HC-5: Notification outages must never revert committed payment completion or refund state.
        }
    }

    private async Task<PayBillExecutionResult> PersistAndReturnPaymentAsync(
        IdempotencyRecord record,
        Payment payment,
        int statusCode,
        string? errorCode,
        string? errorMessage,
        CancellationToken cancellationToken)
    {
        var dto = MapPayment(payment);
        var result = new PayBillExecutionResult(statusCode, false, dto, errorCode, errorMessage);
        record.RecordResponse(payment.PaymentId, statusCode, JsonSerializer.Serialize(result, SerializerOptions));
        await repository.SaveChangesAsync(cancellationToken);
        return result;
    }

    private async Task<PayBillExecutionResult> PersistAndReturnErrorAsync(
        IdempotencyRecord record,
        Guid? paymentId,
        int statusCode,
        string errorCode,
        string errorMessage,
        CancellationToken cancellationToken)
    {
        var result = new PayBillExecutionResult(statusCode, false, null, errorCode, errorMessage);
        record.RecordResponse(paymentId, statusCode, JsonSerializer.Serialize(result, SerializerOptions));
        await repository.SaveChangesAsync(cancellationToken);
        return result;
    }

    private static string ComputeCanonicalRequestHash(
        string billerCode,
        string serviceCode,
        decimal billAmount,
        IReadOnlyDictionary<string, string> inputs)
    {
        var sortedInputs = string.Join(
            "&",
            inputs.OrderBy(kv => kv.Key, StringComparer.Ordinal)
                .Select(kv => $"{kv.Key.Trim()}={kv.Value?.Trim()}"));

        var canonical = $"{billerCode}|{serviceCode}|{billAmount.ToString("F2", CultureInfo.InvariantCulture)}|{sortedInputs}";
        return IdempotencyRecord.ComputeRequestHash(canonical);
    }

    private static string GeneratePaymentReference(DateTimeOffset nowUtc) =>
        $"PLK-{nowUtc:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

    private static int DetermineStatusCode(PaymentState state) =>
        state switch
        {
            PaymentState.Completed => 200,
            PaymentState.SentToBiller or PaymentState.Unknown or PaymentState.FundsHeld or PaymentState.Initiated => 202,
            _ => 422
        };

    internal static PaymentResponseDto MapPayment(Payment p) =>
        new(
            p.PaymentId,
            p.PaymentReference,
            p.BillerCode,
            p.ServiceCode,
            p.State.ToString(),
            p.BillAmount,
            p.ServiceFee,
            p.DiscountAmount,
            p.TotalAmount,
            p.AgentCommission,
            p.CurrencyCode,
            p.ExternalAckReceived,
            p.BillerTransactionReference,
            p.FailureReason,
            p.CreatedAtUtc,
            p.CompletedAtUtc);
}
