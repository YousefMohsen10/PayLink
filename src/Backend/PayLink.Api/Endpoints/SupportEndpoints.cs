using System.Security.Claims;
using PayLink.Modules.PaymentProcessing.Application.Services;
using PayLink.Modules.PaymentProcessing.Domain.Exceptions;

namespace PayLink.Api.Endpoints;

public sealed record ReviewRefundRequestPayload(bool Approve, string ReviewNote);

public static class SupportEndpoints
{
    public static IEndpointRouteBuilder MapSupportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/support")
            .WithTags("Support Payments & Refunds");

        group.MapGet("/payments/{reference}", GetSupportPaymentTimelineAsync)
            .WithName("GetSupportPaymentTimeline");

        group.MapPatch("/refund-requests/{id:guid}", ReviewRefundRequestAsync)
            .WithName("ReviewRefundRequest");

        return endpoints;
    }

    public static async Task<IResult> GetSupportPaymentTimelineAsync(
        string reference,
        HttpContext httpContext,
        PaymentQueryAndRefundService queryService,
        CancellationToken cancellationToken)
    {
        if (!IsSupportOrAdmin(httpContext.User))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var timeline = await queryService.GetSupportTimelineAsync(reference, cancellationToken);
        return timeline is null ? Results.NotFound() : Results.Ok(timeline);
    }

    public static async Task<IResult> ReviewRefundRequestAsync(
        Guid id,
        HttpContext httpContext,
        ReviewRefundRequestPayload payload,
        PaymentQueryAndRefundService queryService,
        CancellationToken cancellationToken)
    {
        if (!IsSupportOrAdmin(httpContext.User))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var reviewerId = ResolveAccountId(httpContext.User);
        if (reviewerId == Guid.Empty)
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        try
        {
            var role = httpContext.User.FindFirstValue(ClaimTypes.Role) ?? "Support";
            var result = await queryService.ReviewRefundRequestAsync(
                id,
                payload.Approve,
                payload.ReviewNote,
                reviewerId,
                role,
                cancellationToken);
            return Results.Ok(result);
        }
        catch (PaymentDomainException ex)
        {
            var status = ex.ErrorCode switch
            {
                "REFUND_REQUEST_NOT_FOUND" or "PAYMENT_NOT_FOUND" => StatusCodes.Status404NotFound,
                "REFUND_REQUEST_ALREADY_PROCESSED" => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest
            };
            return Results.Problem(title: ex.ErrorCode, detail: ex.Message, statusCode: status);
        }
    }

    private static bool IsSupportOrAdmin(ClaimsPrincipal user) =>
        user.IsInRole("Support")
        || user.IsInRole("SupportEmployee")
        || user.IsInRole("Admin")
        || user.IsInRole("Administrator");

    private static Guid ResolveAccountId(ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }
}
