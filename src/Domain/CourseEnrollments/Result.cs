namespace Domain.CourseEnrollments;

/// <summary>
/// Ishod operacije: uspeh sa vrednošću ili očekivani poslovni neuspeh sa stabilnim kodom.
/// </summary>
public sealed record Result<T>(bool Success, T? Value, string? Error)
{
    public static Result<T> Ok(T value) => new(true, value, null);
    public static Result<T> Fail(string error) => new(false, default, error);
}
