using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using PayLink.Modules.AccountsWallet.Application.DTOs;
using PayLink.Modules.AccountsWallet.Application.Services;
using PayLink.Modules.AccountsWallet.Domain.Exceptions;

namespace PayLink.Api.Endpoints;

public static class WalletsEndpoints
{
    public const string IdempotencyKeyHeader = "Idempotency-Key";

    public static IEndpointRouteBuilder MapWalletsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var walletsGroup = endpoints.MapGroup("/api/wallets")
            .WithTags("Wallets");

        walletsGroup.MapGet("/me", GetMyWalletAsync)
            .WithName("GetMyWallet");

        walletsGroup.MapGet("/me/transactions", GetMyTransactionsAsync)
            .WithName("GetMyWalletTransactions");

        walletsGroup.MapPost("/top-up/card", TopUpByCardAsync)
            .WithName("TopUpWalletByCard")
            .WithOpenApi(operation =>
            {
                operation.Parameters ??= new List<IOpenApiParameter>();
                operation.Parameters ??= new List<IOpenApiParameter>();
                operation.Parameters.Add(new OpenApiParameter
                {
                    Name = IdempotencyKeyHeader,
                    In = ParameterLocation.Header,
                    Required = false,
                    Description = "Optional idempotency key for safe top-up retries.",
                    Schema = new OpenApiSchema { Type = JsonSchemaType.String }
                });
                return operation;
            });

        endpoints.MapPost("/api/agent/wallets/{id:guid}/top-up", AgentCashTopUpAsync)
            .WithTags("AgentWallets")
            .WithName("AgentCashTopUp")
            .WithOpenApi(operation =>
            {
                operation.Parameters ??= new List<IOpenApiParameter>();
                operation.Parameters.Add(new OpenApiParameter
                {
                    Name = IdempotencyKeyHeader,
                    In = ParameterLocation.Header,
                    Required = false,
                    Description = "Optional idempotency key for safe agent top-up retries.",
                    Schema = new OpenApiSchema { Type = JsonSchemaType.String }
                });
                return operation;
            });

        return endpoints;
    }

    public static async Task<IResult> GetMyWalletAsync(
        HttpContext httpContext,
        WalletQueryAndTopUpService walletService,
        CancellationToken cancellationToken)
    {
        var accountId = AuthEndpoints.ResolveAccountId(httpContext.User);
        if (accountId == Guid.Empty)
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        if (!IsWalletHolder(AuthEndpoints.ResolveRole(httpContext.User)))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            var summary = await walletService.GetMyWalletSummaryAsync(accountId, cancellationToken);
            return Results.Ok(summary);
        }
        catch (AccountsWalletDomainException ex)
        {
            return MapError(ex);
        }
    }

    public static async Task<IResult> GetMyTransactionsAsync(
        HttpContext httpContext,
        WalletQueryAndTopUpService walletService,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var accountId = AuthEndpoints.ResolveAccountId(httpContext.User);
        if (accountId == Guid.Empty)
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        if (!IsWalletHolder(AuthEndpoints.ResolveRole(httpContext.User)))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            var ledger = await walletService.GetMyLedgerAsync(accountId, page, pageSize, cancellationToken);
            return Results.Ok(ledger);
        }
        catch (AccountsWalletDomainException ex)
        {
            return MapError(ex);
        }
    }

    public static async Task<IResult> TopUpByCardAsync(
        HttpContext httpContext,
        CardTopUpCommand command,
        WalletQueryAndTopUpService walletService,
        CancellationToken cancellationToken)
    {
        var accountId = AuthEndpoints.ResolveAccountId(httpContext.User);
        if (accountId == Guid.Empty)
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        if (!string.Equals(AuthEndpoints.ResolveRole(httpContext.User), "Customer", StringComparison.OrdinalIgnoreCase))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var headerKey = httpContext.Request.Headers[IdempotencyKeyHeader].ToString();
        var effectiveCommand = string.IsNullOrWhiteSpace(command.IdempotencyKey) && !string.IsNullOrWhiteSpace(headerKey)
            ? command with { IdempotencyKey = headerKey }
            : command;

        try
        {
            var result = await walletService.TopUpByCardAsync(accountId, effectiveCommand, cancellationToken);
            return Results.Ok(result);
        }
        catch (AccountsWalletDomainException ex)
        {
            return MapError(ex);
        }
    }

    public static async Task<IResult> AgentCashTopUpAsync(
        Guid id,
        HttpContext httpContext,
        AgentCashTopUpCommand command,
        WalletQueryAndTopUpService walletService,
        CancellationToken cancellationToken)
    {
        var agentId = AuthEndpoints.ResolveAccountId(httpContext.User);
        if (agentId == Guid.Empty)
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        if (!string.Equals(AuthEndpoints.ResolveRole(httpContext.User), "Agent", StringComparison.OrdinalIgnoreCase))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var headerKey = httpContext.Request.Headers[IdempotencyKeyHeader].ToString();
        var effectiveCommand = string.IsNullOrWhiteSpace(command.IdempotencyKey) && !string.IsNullOrWhiteSpace(headerKey)
            ? command with { IdempotencyKey = headerKey }
            : command;

        try
        {
            var result = await walletService.AgentCashTopUpAsync(id, agentId, effectiveCommand, cancellationToken);
            return Results.Ok(result);
        }
        catch (AccountsWalletDomainException ex)
        {
            return MapError(ex);
        }
    }

    private static bool IsWalletHolder(string? role) =>
        string.Equals(role, "Customer", StringComparison.OrdinalIgnoreCase)
        || string.Equals(role, "Agent", StringComparison.OrdinalIgnoreCase);

    private static IResult MapError(AccountsWalletDomainException ex)
    {
        var status = ex.ErrorCode switch
        {
            "WALLET_NOT_FOUND" => StatusCodes.Status404NotFound,
            "IDEMPOTENCY_KEY_PAYLOAD_MISMATCH" => StatusCodes.Status409Conflict,
            "WALLET_NOT_ACTIVE" => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status400BadRequest
        };

        return Results.Problem(title: ex.ErrorCode, detail: ex.Message, statusCode: status);
    }
}
