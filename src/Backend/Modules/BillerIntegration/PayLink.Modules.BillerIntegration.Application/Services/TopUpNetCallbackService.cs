using System.Security.Cryptography;
using System.Text;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.BillerIntegration.Application.Abstractions;
using PayLink.Modules.BillerIntegration.Application.DTOs;
using PayLink.Modules.BillerIntegration.Domain.Entities;

namespace PayLink.Modules.BillerIntegration.Application.Services;

public sealed class TopUpNetCallbackService(
    IBillerIntegrationRepository repository,
    IDateTimeProvider clock,
    TopUpNetCallbackOptions options)
{
    public async Task<CallbackProcessingResult> ProcessAsync(TopUpNetCallbackCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var signatureValid = IsValidSignature(command.RawPayload, command.Signature);
        var outcome = ParseOutcome(command.Status);
        var existing = await repository.GetCallbackAsync("TOPUPNET", command.PaymentReference, command.CallbackId, cancellationToken);
        var isDuplicate = existing is not null;
        var payloadHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(command.RawPayload))).ToLowerInvariant();

        if (!isDuplicate)
        {
            await repository.AddCallbackAsync(new BillerCallbackLog(
                Guid.NewGuid(), "TOPUPNET", command.PaymentReference.Trim(), command.CallbackId.Trim(), command.Status.Trim(), payloadHash,
                isDuplicate: false, signatureValid, command.RawPayload, clock.UtcNow.UtcDateTime), cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
        }

        if (!signatureValid)
        {
            return new CallbackProcessingResult(false, isDuplicate, false, null, "INVALID_CALLBACK_SIGNATURE", "TopUpNet callback signature is invalid.");
        }

        if (outcome is null)
        {
            return new CallbackProcessingResult(false, isDuplicate, true, null, "INVALID_CALLBACK_STATUS", "TopUpNet callback status is not supported.");
        }

        return new CallbackProcessingResult(true, isDuplicate, true, outcome);
    }

    private bool IsValidSignature(string rawPayload, string suppliedSignature)
    {
        if (string.IsNullOrWhiteSpace(suppliedSignature) || string.IsNullOrWhiteSpace(options.SigningSecret)) return false;
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(options.SigningSecret), Encoding.UTF8.GetBytes(rawPayload));
        try { return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(suppliedSignature)); }
        catch (FormatException) { return false; }
    }

    private static BillerPaymentStatus? ParseOutcome(string status) => status.Trim().ToLowerInvariant() switch
    {
        "success" or "completed" => BillerPaymentStatus.Completed,
        "failed" or "failure" => BillerPaymentStatus.Failed,
        "accepted" => BillerPaymentStatus.Accepted,
        "unknown" => BillerPaymentStatus.Unknown,
        _ => null
    };
}

public sealed class TopUpNetCallbackOptions
{
    public const string SectionName = "BillerIntegration:TopUpNet";
    public string SigningSecret { get; set; } = "development-topupnet-secret-change-me";
}
