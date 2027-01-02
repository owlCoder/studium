namespace Domain.CourseEnrollments;

/// <summary>
/// Ishod operacije: uspeh sa vrednošću ili očekivani poslovni neuspeh sa kodom greške.
/// Pravi se samo preko Ok/Fail, pa ne može nastati nedosledno stanje (npr. uspeh sa greškom).
/// </summary>
public sealed record Result<T>
{
    private Result(bool success, T? value, string? error)
    {
        Success = success;
        Value = value;
        Error = error;
    }

    public bool Success { get; }
    public T? Value { get; }

    /// <summary>Kod greške (npr. iz EnrollmentErrorCodes); null kada je operacija uspela.</summary>
    public string? Error { get; }

    public static Result<T> Ok(T value) => new(true, value, null);
    public static Result<T> Fail(string error) => new(false, default, error);
}
