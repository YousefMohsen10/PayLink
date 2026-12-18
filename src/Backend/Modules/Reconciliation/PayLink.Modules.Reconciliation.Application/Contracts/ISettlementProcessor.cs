using PayLink.Modules.Reconciliation.Domain.Entities;

namespace PayLink.Modules.Reconciliation.Application.Contracts;

public interface ISettlementProcessor
{
    Task<bool> RecordPaymentOutcomeAsync(PaymentOutcomeProjection outcome, CancellationToken cancellationToken = default);
}
