using Domain.Common;

namespace Domain.Enrollments;

/// <summary>
/// Članstvo studenta na konkretnom izvođenju predmeta (ST-006).
/// Nastaje samo kroz <see cref="Create"/>, pa neispravno članstvo ne može da postoji (ADR-0006).
/// </summary>
public sealed class Enrollment
{
    public Guid Id { get; }
    public Guid StudentId { get; }
    public Guid CourseOfferingId { get; }
    public DateTimeOffset EnrolledAt { get; }
    public EnrollmentStatus Status { get; private set; }

    public bool IsActive => Status == EnrollmentStatus.Active;

    private Enrollment(
        Guid id,
        Guid studentId,
        Guid courseOfferingId,
        DateTimeOffset enrolledAt)
    {
        Id = id;
        StudentId = studentId;
        CourseOfferingId = courseOfferingId;
        EnrolledAt = enrolledAt;
        Status = EnrollmentStatus.Active;
    }

    /// <summary>
    /// Pravi aktivno članstvo sa datumom upisa; odbija prazne identifikatore.
    /// </summary>
    public static Result<Enrollment> Create(
        Guid id,
        Guid studentId,
        Guid courseOfferingId,
        DateTimeOffset enrolledAt)
    {
        if (id == Guid.Empty)
            return Result<Enrollment>.Failure(EnrollmentErrors.MissingId);

        if (studentId == Guid.Empty)
            return Result<Enrollment>.Failure(EnrollmentErrors.MissingStudent);

        if (courseOfferingId == Guid.Empty)
            return Result<Enrollment>.Failure(EnrollmentErrors.MissingCourseOffering);

        return Result<Enrollment>.Success(
            new Enrollment(id, studentId, courseOfferingId, enrolledAt));
    }

    /// <summary>
    /// Prekida članstvo. Ako je već prekinuto, vraća neuspeh i stanje se ne menja.
    /// </summary>
    public Result End()
    {
        if (Status == EnrollmentStatus.Ended)
            return Result.Failure(EnrollmentErrors.AlreadyEnded);

        Status = EnrollmentStatus.Ended;
        return Result.Success();
    }
}
