namespace KinAikya.Application.Common;

public enum ResultStatus
{
    Ok,
    Invalid,
    Conflict,
}

/// <summary>Expected outcomes of a use case. Exceptions are for bugs only.</summary>
public sealed class Result<T>
{
    private static readonly IReadOnlyDictionary<string, string[]> NoErrors = new Dictionary<string, string[]>();

    private Result(ResultStatus status, T? value, string? error, IReadOnlyDictionary<string, string[]>? errors)
    {
        Status = status;
        Value = value;
        Error = error;
        Errors = errors ?? NoErrors;
    }

    public ResultStatus Status { get; }
    public T? Value { get; }

    /// <summary>The message for a Conflict. Null for Ok and Invalid.</summary>
    public string? Error { get; }

    /// <summary>Field name to messages, for Invalid. Empty for Ok and Conflict.</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public bool IsSuccess => Status == ResultStatus.Ok;

    internal static Result<T> Create(
        ResultStatus status, T? value, string? error, IReadOnlyDictionary<string, string[]>? errors) =>
        new(status, value, error, errors);
}

public static class Result
{
    public static Result<T> Ok<T>(T value) => Result<T>.Create(ResultStatus.Ok, value, null, null);

    /// <summary>A business-rule failure tied to request fields, returned as a 400 validation problem.</summary>
    public static Result<T> Invalid<T>(IReadOnlyDictionary<string, string[]> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        if (errors.Count == 0)
            throw new ArgumentException("An Invalid result needs at least one field error.", nameof(errors));

        return Result<T>.Create(ResultStatus.Invalid, default, null, errors);
    }

    /// <summary>A single field error.</summary>
    public static Result<T> Invalid<T>(string field, string message) =>
        Invalid<T>(new Dictionary<string, string[]> { [field] = [message] });

    public static Result<T> Conflict<T>(string error) => Result<T>.Create(ResultStatus.Conflict, default, error, null);
}
