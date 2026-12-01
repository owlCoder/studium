using Application.Enrollments;
using Domain.Enrollments;

namespace Infrastructure.Demo;

/// <summary>
/// Demonstraciona implementacija <see cref="IEnrollmentReader"/>.
/// Sadrži jednog aktivnog studenta za testiranje guard-a.
/// </summary>
public sealed class DemoEnrollmentReader : IEnrollmentReader
{
    // Demo podaci: aktivan student na izvođenju predmeta.
    private static readonly Guid ActiveStudentId =
        Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly Guid ActiveOfferingId =
        Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly List<Enrollment> _enrollments;

    public DemoEnrollmentReader()
    {
        _enrollments = new List<Enrollment>
        {
            new(
                Guid.NewGuid(),
                ActiveStudentId,
                ActiveOfferingId,
                DateTimeOffset.UtcNow)
        };
    }

    public Task<Enrollment?> GetActiveAsync(
        Guid courseOfferingId,
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        var found = _enrollments.FirstOrDefault(e =>
            e.CourseOfferingId == courseOfferingId &&
            e.StudentId == studentId &&
            e.IsActive);

        return Task.FromResult(found);
    }
}
