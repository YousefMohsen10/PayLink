using PayLink.BuildingBlocks.Application.Contracts;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.BillerIntegration.Application.Abstractions;
using PayLink.Modules.BillerIntegration.Domain.Entities;

namespace PayLink.Modules.BillerIntegration.Application.Services;

public sealed class BillerGatewayService(
    IEnumerable<IBillerAdapter> adapters,
    IBillerIntegrationRepository repository,
    IDateTimeProvider clock) : IBillerGateway
{
    private readonly IReadOnlyDictionary<string, IBillerAdapter> _adapters = adapters.ToDictionary(adapter => adapter.BillerCode, StringComparer.OrdinalIgnoreCase);

    public async Task<OperationResult<BillerInquiryResult>> InquireAsync(BillerInquiryRequest request, CancellationToken cancellationToken = default)
    {
        var adapter = FindAdapter(request.BillerCode);
        if (adapter is null) return OperationResult<BillerInquiryResult>.Failure("BILLER_ADAPTER_NOT_FOUND", $"No adapter is configured for '{request.BillerCode}'.");
        try { return OperationResult<BillerInquiryResult>.Success(await adapter.InquireAsync(request, cancellationToken)); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { return OperationResult<BillerInquiryResult>.Failure("BILLER_UNAVAILABLE", ex.Message); }
    }

    public async Task<OperationResult<BillerPaymentResult>> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default)
    {
        var adapter = FindAdapter(request.BillerCode);
        if (adapter is null) return OperationResult<BillerPaymentResult>.Failure("BILLER_ADAPTER_NOT_FOUND", $"No adapter is configured for '{request.BillerCode}'.");
        try
        {
            var outcome = await adapter.PayAsync(request, cancellationToken);
            await RecordTransactionAsync(request, adapter, outcome.Status, outcome.BillerReference, outcome.Message, cancellationToken);
            return OperationResult<BillerPaymentResult>.Success(outcome);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            await RecordTransactionAsync(request, adapter, BillerPaymentStatus.Unknown, null, ex.Message, cancellationToken);
            return OperationResult<BillerPaymentResult>.Failure("BILLER_TIMEOUT", ex.Message);
        }
    }

    public async Task<OperationResult<BillerPaymentStatus>> CheckStatusAsync(BillerStatusRequest request, CancellationToken cancellationToken = default)
    {
        var adapter = FindAdapter(request.BillerCode);
        if (adapter is null) return OperationResult<BillerPaymentStatus>.Failure("BILLER_ADAPTER_NOT_FOUND", $"No adapter is configured for '{request.BillerCode}'.");
        try { return OperationResult<BillerPaymentStatus>.Success(await adapter.CheckStatusAsync(request, cancellationToken)); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { return OperationResult<BillerPaymentStatus>.Failure("BILLER_TIMEOUT", ex.Message); }
    }

    private IBillerAdapter? FindAdapter(string billerCode) => _adapters.GetValueOrDefault(billerCode.Trim());

    private static BillerTransactionStatus ToTransactionStatus(BillerPaymentStatus status) => status switch
    {
        BillerPaymentStatus.Completed => BillerTransactionStatus.Completed,
        BillerPaymentStatus.Failed => BillerTransactionStatus.Failed,
        BillerPaymentStatus.Accepted => BillerTransactionStatus.Accepted,
        _ => BillerTransactionStatus.Unknown
    };

    private static void ScheduleRetries(BillerTransaction transaction, DateTime nowUtc)
    {
        transaction.ScheduleStatusRetry(1, nowUtc.AddMinutes(1));
        transaction.ScheduleStatusRetry(2, nowUtc.AddMinutes(5));
        transaction.ScheduleStatusRetry(3, nowUtc.AddMinutes(15));
    }

    private async Task RecordTransactionAsync(BillerPaymentRequest request, IBillerAdapter adapter, BillerPaymentStatus status, string? billerReference, string? message, CancellationToken cancellationToken)
    {
        var nowUtc = clock.UtcNow.UtcDateTime;
        var transaction = new BillerTransaction(Guid.NewGuid(), request.PaymentReference, request.BillerCode.Trim().ToUpperInvariant(), request.ServiceCode.Trim().ToUpperInvariant(), adapter.BillerCode, request.Amount, nowUtc);
        transaction.RecordOutcome(ToTransactionStatus(status), billerReference, message, nowUtc);
        if (status == BillerPaymentStatus.Unknown) ScheduleRetries(transaction, nowUtc);
        await repository.AddTransactionAsync(transaction, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
    }
}
