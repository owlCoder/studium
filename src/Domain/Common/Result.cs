namespace Domain.Common;

/// <summary>
/// Ishod operacije koja može da ne uspe, bez bacanja izuzetka.
/// Uspeh nosi vrednost (<see cref="Value"/>), neuspeh nosi poruku greške (<see cref="Error"/>).
/// Pozivalac uvek proverava <see cref="IsSuccess"/> pre upotrebe vrednosti.
/// </summary>
public sealed class Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string Error { get; }

    private Result(bool isSuccess, T? value, string error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    public static Result<T> Success(T value) => new(true, value, string.Empty);

    public static Result<T> Failure(string error) => new(false, default, error);
}
