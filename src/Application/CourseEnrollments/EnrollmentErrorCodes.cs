namespace Application.CourseEnrollments;

/// <summary>
/// Stabilni kodovi neuspeha upisa. Kod se ne menja kada se promeni tekst poruke.
/// </summary>
public static class EnrollmentErrorCodes
{
    public const string NotAuthenticated = "NotAuthenticated";
    public const string NotTeacherOfOffering = "NotTeacherOfOffering";
    public const string InvalidEnrollmentData = "InvalidEnrollmentData";
    public const string AlreadyActiveEnrollment = "AlreadyActiveEnrollment";
}
