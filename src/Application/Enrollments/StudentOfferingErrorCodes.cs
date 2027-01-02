namespace Application.Enrollments;

/// <summary>
/// Stabilni kodovi neuspjeha upita izvođenja studenta (US-7.1).
/// Kod se ne mijenja kada se promijeni tekst poruke.
/// </summary>
public static class StudentOfferingErrorCodes
{
    public const string StudentRequired = "StudentRequired";
    public const string RequestCancelled = "RequestCancelled";
}
