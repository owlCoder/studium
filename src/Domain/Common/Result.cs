namespace Domain.Common;

/// <summary>
/// Ishod operacije bez bacanja izuzetaka: uspeh ili greška sa porukom.
/// </summary>
public class Result
{
    protected Result(bool isSuccess, string error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public string Error { get; }

    public static Result Success() => new(true, string.Empty);
    public static Result Failure(string error) => new(false, error);
}

/// <summary>
/// Ishod operacije koja u slučaju uspeha vraća i vrednost (npr. Id novog zapisa).
/// Value čitati samo kad je IsSuccess true.
/// </summary>
public sealed class Result<T> : Result
{
    private Result(bool isSuccess, T? value, string error) : base(isSuccess, error)
    {
        Value = value;
    }

    public T? Value { get; }

    public static Result<T> Success(T value) => new(true, value, string.Empty);
    public static new Result<T> Failure(string error) => new(false, default, error);

    /// <summary>Neuspeh koji nosi praznu vrednost umesto null (npr. praznu listu).</summary>
    public static Result<T> Failure(string error, T fallback) => new(false, fallback, error);
}
