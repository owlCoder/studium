using Domain.Common;
using Domain.Enrollments;

namespace Application.Enrollments;

/// <summary>
/// Potvrda koju nastavnik dobija nakon uspešnog upisa studenta (ST-006).
/// </summary>
public sealed class EnrollmentConfirmation
{
    public Guid EnrollmentId { get; }
    public Guid StudentId { get; }
    public Guid CourseOfferingId { get; }
    public DateTimeOffset EnrolledAt { get; }
    public EnrollmentStatus Status { get; }

    public EnrollmentConfirmation(
        Guid enrollmentId,
        Guid studentId,
        Guid courseOfferingId,
        DateTimeOffset enrolledAt,
        EnrollmentStatus status)
    {
        EnrollmentId = enrollmentId;
        StudentId = studentId;
        CourseOfferingId = courseOfferingId;
        EnrolledAt = enrolledAt;
        Status = status;
    }

    /// <summary>
    /// Pravi potvrdu iz članstva; bez članstva vraća neuspeh umesto izuzetka (ADR-0006).
    /// </summary>
    public static Result<EnrollmentConfirmation> From(Enrollment? enrollment)
    {
        if (enrollment is null)
            return Result<EnrollmentConfirmation>.Failure(EnrollmentErrors.MissingEnrollment);

        return Result<EnrollmentConfirmation>.Success(new EnrollmentConfirmation(
            enrollment.Id,
            enrollment.StudentId,
            enrollment.CourseOfferingId,
            enrollment.EnrolledAt,
            enrollment.Status));
    }
}
