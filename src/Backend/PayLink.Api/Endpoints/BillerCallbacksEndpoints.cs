using PayLink.Modules.BillerIntegration.Application.DTOs;
using PayLink.Modules.BillerIntegration.Application.Services;
using PayLink.Modules.PaymentProcessing.Application.Services;

namespace PayLink.Api.Endpoints;

public static class BillerCallbacksEndpoints
{
    public static IEndpointRouteBuilder MapBillerCallbacksEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/callbacks/topupnet", HandleTopUpNetAsync)
            .AllowAnonymous()
            .WithTags("BillerCallbacks")
            .WithName("HandleTopUpNetCallback");
        return endpoints;
    }

    public static async Task<IResult> HandleTopUpNetAsync(
        TopUpNetCallbackCommand command,
        TopUpNetCallbackService callbacks,
        PaymentOrchestratorService payments,
        CancellationToken cancellationToken)
    {
        var callback = await callbacks.ProcessAsync(command, cancellationToken);
        if (!callback.SignatureValid) return Results.Unauthorized();
        if (!callback.Accepted || callback.Outcome is null)
        {
            return Results.Problem(title: callback.ErrorCode, detail: callback.ErrorMessage, statusCode: StatusCodes.Status400BadRequest);
        }

        if (!callback.IsDuplicate)
        {
            try
            {
                await payments.ResolveAsyncOutcomeAsync(command.PaymentReference, callback.Outcome.Value, command.BillerReference, command.Reason, "TopUpNetCallback", cancellationToken);
            }
            catch (Exception ex) when (ex.GetType().Name == "PaymentDomainException")
            {
                return Results.NotFound();
            }
        }

        return Results.Ok(new { duplicate = callback.IsDuplicate });
    }
}
