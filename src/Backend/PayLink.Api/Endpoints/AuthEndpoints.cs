using System.Security.Claims;
using PayLink.Modules.AccountsWallet.Application.DTOs;
using PayLink.Modules.AccountsWallet.Application.Services;
using PayLink.Modules.AccountsWallet.Domain.Exceptions;

namespace PayLink.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var authGroup = endpoints.MapGroup("/api/auth")
            .WithTags("Auth");

        authGroup.MapPost("/register", RegisterAsync)
            .AllowAnonymous()
            .WithName("RegisterAccount");

        authGroup.MapPost("/login", LoginAsync)
            .AllowAnonymous()
            .WithName("LoginAccount");

        endpoints.MapPatch("/api/admin/accounts/{id:guid}/verify", VerifyAccountAsync)
            .WithTags("AdminAccounts")
            .WithName("VerifyAccount");

        return endpoints;
    }

    public static async Task<IResult> RegisterAsync(
        RegisterAccountCommand command,
        AccountAuthService authService,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await authService.RegisterAsync(command, cancellationToken);
            return Results.Created($"/api/accounts/{result.AccountId}", result);
        }
        catch (AccountsWalletDomainException ex)
        {
            return MapError(ex);
        }
    }

    public static async Task<IResult> LoginAsync(
        LoginCommand command,
        AccountAuthService authService,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await authService.LoginAsync(command, cancellationToken);
            return Results.Ok(result);
        }
        catch (AccountsWalletDomainException ex)
        {
            return MapError(ex);
        }
    }

    public static async Task<IResult> VerifyAccountAsync(
        Guid id,
        HttpContext httpContext,
        AccountAuthService authService,
        CancellationToken cancellationToken)
    {
        var actorId = ResolveAccountId(httpContext.User);
        if (actorId == Guid.Empty)
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        var role = ResolveRole(httpContext.User);
        if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(role, "Administrator", StringComparison.OrdinalIgnoreCase))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            var result = await authService.VerifyAccountAsync(id, actorId, role!, cancellationToken);
            return Results.Ok(result);
        }
        catch (AccountsWalletDomainException ex)
        {
            return MapError(ex);
        }
    }

    private static IResult MapError(AccountsWalletDomainException ex)
    {
        var status = ex.ErrorCode switch
        {
            "EMAIL_ALREADY_EXISTS" or "PHONE_ALREADY_EXISTS" => StatusCodes.Status409Conflict,
            "INVALID_CREDENTIALS" => StatusCodes.Status401Unauthorized,
            "ACCOUNT_DISABLED" or "FORBIDDEN" or "ROLE_NOT_SELF_ASSIGNABLE" => StatusCodes.Status403Forbidden,
            "ACCOUNT_NOT_FOUND" => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status400BadRequest
        };

        return Results.Problem(title: ex.ErrorCode, detail: ex.Message, statusCode: status);
    }

    internal static Guid ResolveAccountId(ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }

    internal static string? ResolveRole(ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.Role) ?? user.FindFirstValue("role");
}
