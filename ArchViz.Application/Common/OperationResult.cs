namespace ArchViz.Application.Common;

public enum OperationStatus
{
    Success,
    NotFound,
    Conflict,
    Invalid
}

/// <summary>
/// Outcome of a command handler. NotFound also covers resources the user may not see,
/// so the API does not reveal that they exist.
/// </summary>
public sealed record OperationResult(OperationStatus Status, int? Id = null, string? Error = null)
{
    public static OperationResult Success(int? id = null) => new(OperationStatus.Success, id);

    public static OperationResult NotFound() => new(OperationStatus.NotFound);

    public static OperationResult Conflict(string error) => new(OperationStatus.Conflict, Error: error);

    public static OperationResult Invalid(string error) => new(OperationStatus.Invalid, Error: error);
}

/// <summary>Outcome of a command handler that returns data on success.</summary>
public sealed record OperationResult<T>(OperationStatus Status, T? Value = default, string? Error = null)
{
    public static OperationResult<T> Success(T value) => new(OperationStatus.Success, value);

    public static OperationResult<T> NotFound() => new(OperationStatus.NotFound);

    public static OperationResult<T> Conflict(string error) => new(OperationStatus.Conflict, Error: error);

    public static OperationResult<T> Invalid(string error) => new(OperationStatus.Invalid, Error: error);
}
