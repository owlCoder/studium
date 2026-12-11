using System;
using Domain.Enrollments;

namespace Application.DTOs;

/// <summary>
/// Stavka spiska članova izvođenja (ST-006): student, datum upisa i status članstva.
/// Status je naziv iz <see cref="EnrollmentStatus"/> ("Active" ili "Ended").
/// </summary>
public record StudentEnrollmentDto(Guid EnrollmentId, Guid StudentId, bool IsActive)
{
    public DateTimeOffset EnrolledAt { get; init; }

    public string Status { get; init; } = string.Empty;

    public static StudentEnrollmentDto FromEnrollment(Enrollment enrollment) =>
        new(enrollment.Id, enrollment.StudentId, enrollment.IsActive)
        {
            EnrolledAt = enrollment.EnrolledAt,
            Status = enrollment.Status.ToString()
        };
}
