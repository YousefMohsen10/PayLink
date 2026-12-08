namespace PayLink.BuildingBlocks.Application.Contracts.Fraud;

/// <summary>
/// Public contract for evaluating whether a proposed payment may proceed.
/// FraudChecks owns the underlying rules and block state.
/// </summary>
public interface IFraudAssessment
{
    Task<FraudAssessmentResult> EvaluateAsync(FraudAssessmentRequest request, CancellationToken cancellationToken = default);
}

public sealed record FraudAssessmentRequest(Guid AccountId, decimal BillAmount, DateTimeOffset RequestedAtUtc);

public sealed record FraudAssessmentResult(bool IsApproved, string? ReasonCode = null, string? Message = null)
{
    public static FraudAssessmentResult Approved() => new(true);
}
