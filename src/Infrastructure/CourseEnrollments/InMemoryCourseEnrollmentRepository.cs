using Application.CourseEnrollments;
using Application.DTOs;
using Application.Enrollments;
using Application.Interfaces;
using Domain.Enrollments;

namespace Infrastructure.CourseEnrollments;

/// <summary>
/// Jedno skladište članstava za ST-006: upis, pretraga i prekid (IEnrollmentRepository)
/// i provera aktivnog članstva (IEnrollmentReader) rade nad istim podacima.
/// </summary>
public sealed class InMemoryCourseEnrollmentRepository :
    ICourseEnrollmentRepository, IEnrollmentRepository, IEnrollmentReader
{
    private readonly List<Enrollment> _enrollments;
    private readonly object _lock = new();

    public InMemoryCourseEnrollmentRepository(IEnumerable<Enrollment>? enrollments = null)
    {
        _enrollments = enrollments?.ToList() ?? new List<Enrollment>();
    }

    public Task<bool> TryAddActiveEnrollmentAsync(Enrollment enrollment, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var alreadyActive = _enrollments.Any(e =>
                e.CourseOfferingId == enrollment.CourseOfferingId &&
                e.StudentId == enrollment.StudentId &&
                e.IsActive);

            if (alreadyActive)
            {
                return Task.FromResult(false);
            }

            _enrollments.Add(enrollment);
            return Task.FromResult(true);
        }
    }

    public Task<IReadOnlyList<Enrollment>> GetByOfferingAsync(Guid courseOfferingId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<Enrollment> enrollments = _enrollments
                .Where(e => e.CourseOfferingId == courseOfferingId)
                .OrderBy(e => e.EnrolledAt)
                .ToList();

            return Task.FromResult(enrollments);
        }
    }

    public Task<Enrollment?> GetActiveAsync(Guid courseOfferingId, Guid studentId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var active = _enrollments.FirstOrDefault(e =>
                e.CourseOfferingId == courseOfferingId &&
                e.StudentId == studentId &&
                e.IsActive);

            return Task.FromResult(active);
        }
    }

    public Task<List<StudentEnrollmentDto>> GetEnrollmentsByOfferingAsync(Guid offeringId)
    {
        lock (_lock)
        {
            var enrollments = _enrollments
                .Where(e => e.CourseOfferingId == offeringId && e.IsActive)
                .Select(e => new StudentEnrollmentDto(e.Id, e.StudentId, e.IsActive))
                .ToList();

            return Task.FromResult(enrollments);
        }
    }

    public Task<Enrollment?> GetByIdAsync(Guid enrollmentId)
    {
        lock (_lock)
        {
            return Task.FromResult(_enrollments.FirstOrDefault(e => e.Id == enrollmentId));
        }
    }

    public Task SaveChangesAsync() => Task.CompletedTask;
}
