namespace Domain.Common;

/// <summary>
/// Ishod operacije bez vrijednosti: uspjeh ili očekivani neuspjeh sa stabilnim kodom.
/// Očekivani neuspjeh se ne prijavljuje izuzetkom.
/// </summary>
public sealed class Result
{
    private Result(bool success, string error)
    {
        Success = success;
        Error = error;
    }

    public bool Success { get; }

    /// <summary>Kod neuspjeha; prazan string kada je operacija uspjela.</summary>
    public string Error { get; }

    public static Result Ok() => new(true, string.Empty);

    public static Result Fail(string error) => new(false, string.IsNullOrWhiteSpace(error) ? "UnknownError" : error);
}
