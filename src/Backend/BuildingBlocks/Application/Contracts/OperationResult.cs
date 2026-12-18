namespace PayLink.BuildingBlocks.Application.Contracts;

/// <summary>
/// Represents the outcome of a cross-module operation without leaking module-specific exceptions.
/// </summary>
public sealed record OperationResult(bool Succeeded, string? FailureCode = null, string? FailureMessage = null)
{
    public static OperationResult Success() => new(true);

    public static OperationResult Failure(string code, string message) => new(false, code, message);
}

/// <summary>
/// Represents the outcome of a cross-module operation that returns data on success.
/// </summary>
public sealed record OperationResult<T>(bool Succeeded, T? Value = default, string? FailureCode = null, string? FailureMessage = null)
{
    public static OperationResult<T> Success(T value) => new(true, value);

    public static OperationResult<T> Failure(string code, string message) => new(false, default, code, message);
}
