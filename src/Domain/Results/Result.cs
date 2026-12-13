using System.Diagnostics.CodeAnalysis;

namespace Domain.Results;

public sealed record Error(string Code, string Message)
{
    internal static readonly Error MissingError = new("MissingResultError", "Kod i poruka greške su obavezni.");
    internal static readonly Error MissingValue = new("MissingResultValue", "Vrednost uspešnog rezultata je obavezna.");

    internal static Error Normalize(Error? error) =>
        error is not null && !string.IsNullOrWhiteSpace(error.Code) && !string.IsNullOrWhiteSpace(error.Message)
            ? error
            : MissingError;
}

public sealed class Result
{
    private Result(Error? error) => Error = error;

    public Error? Error { get; }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public static Result Success() => new(null);
    public static Result Failure(Error? error) => new(Error.Normalize(error));
}

public sealed class Result<T> where T : notnull
{
    private Result(T? value, Error? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }
    public Error? Error { get; }

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public static Result<T> Success(T value) =>
        value is null ? Failure(Error.MissingValue) : new(value, null);

    public static Result<T> Failure(Error? error) => new(default, Error.Normalize(error));
}
