using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.BillerIntegration.Application.Abstractions;
using PayLink.Modules.BillerIntegration.Application.DTOs;
using PayLink.Modules.BillerIntegration.Domain.Entities;

namespace PayLink.Modules.BillerIntegration.Application.Services;

public sealed class BillerRetryService(
    IBillerIntegrationRepository repository,
    IBillerGateway gateway,
    IDateTimeProvider clock)
{
    public async Task<IReadOnlyList<RetryExecutionResult>> ExecuteDueAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<RetryExecutionResult>();
        var nowUtc = clock.UtcNow.UtcDateTime;
        foreach (var schedule in await repository.GetDueRetriesAsync(nowUtc, cancellationToken))
        {
            var transaction = await repository.GetTransactionAsync(schedule.PaymentReference, cancellationToken);
            if (transaction is null || transaction.Status != BillerTransactionStatus.Unknown)
            {
                schedule.Complete(BillerRetryOutcome.Cancelled, nowUtc, "Transaction is no longer unknown.");
                continue;
            }

            var result = await gateway.CheckStatusAsync(new BillerStatusRequest(transaction.BillerCode, transaction.PaymentReference), cancellationToken);
            var outcome = result.Succeeded ? result.Value : BillerPaymentStatus.Unknown;
            var retryOutcome = outcome switch
            {
                BillerPaymentStatus.Completed => BillerRetryOutcome.Completed,
                BillerPaymentStatus.Failed => BillerRetryOutcome.Failed,
                _ => BillerRetryOutcome.StillUnknown
            };
            schedule.Complete(retryOutcome, nowUtc, result.FailureMessage);
            transaction.RecordOutcome(ToTransactionStatus(outcome), transaction.BillerReference, result.FailureMessage, nowUtc);
            if (outcome is BillerPaymentStatus.Completed or BillerPaymentStatus.Failed)
            {
                transaction.ClearNextRetry(nowUtc);
            }
            results.Add(new RetryExecutionResult(transaction.PaymentReference, schedule.AttemptNumber, outcome, transaction.BillerReference, result.FailureMessage));
        }

        await repository.SaveChangesAsync(cancellationToken);
        return results;
    }

    private static BillerTransactionStatus ToTransactionStatus(BillerPaymentStatus status) => status switch
    {
        BillerPaymentStatus.Completed => BillerTransactionStatus.Completed,
        BillerPaymentStatus.Failed => BillerTransactionStatus.Failed,
        BillerPaymentStatus.Accepted => BillerTransactionStatus.Accepted,
        _ => BillerTransactionStatus.Unknown
    };
}
