namespace Domain.CourseEnrollments;

public enum EnrollmentStatus
{
    Active,
    Terminated
}

/// <summary>
/// Članstvo studenta na izvođenju predmeta (ST-006). Nastaje samo kroz Create, pa ne može biti nevalidno.
/// </summary>
public sealed class CourseEnrollment
{
    public const string InvalidEnrollmentData = "InvalidEnrollmentData";

    public Guid Id { get; }
    public Guid CourseExecutionId { get; }
    public Guid StudentId { get; }
    public DateTime EnrolledAt { get; }
    public EnrollmentStatus Status { get; }

    private CourseEnrollment(Guid id, Guid courseExecutionId, Guid studentId, DateTime enrolledAt)
    {
        Id = id;
        CourseExecutionId = courseExecutionId;
        StudentId = studentId;
        EnrolledAt = enrolledAt;
        Status = EnrollmentStatus.Active;
    }

    public static Result<CourseEnrollment> Create(Guid id, Guid courseExecutionId, Guid studentId, DateTime enrolledAt)
    {
        if (id == Guid.Empty || courseExecutionId == Guid.Empty || studentId == Guid.Empty)
        {
            return Result<CourseEnrollment>.Fail(InvalidEnrollmentData);
        }

        return Result<CourseEnrollment>.Ok(new CourseEnrollment(id, courseExecutionId, studentId, enrolledAt));
    }
}
