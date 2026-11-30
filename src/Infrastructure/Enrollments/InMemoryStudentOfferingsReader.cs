using Application.Enrollments;
using Domain.Courses;
using Domain.Enrollments;
using Domain.Offerings;

namespace Infrastructure.Enrollments;
/// <summary>
/// US-7.1: memorijski adapter za upit izvođenja studenta.
/// Ako se isti ID pojavi dvaput, zadržava se prvi zapis; ništa ne baca izuzetak.
/// </summary>
public sealed class InMemoryStudentOfferingsReader : IStudentOfferingsReader
{
    
    private readonly Dictionary<Guid, HashSet<Guid>> _activeOfferingsByStudent = new();

    
    private readonly Dictionary<Guid, Offering> _offeringsById = new();

    private readonly Dictionary<Guid, Course> _coursesById = new();

    public InMemoryStudentOfferingsReader(IEnumerable<Course> courses, IEnumerable<Offering> offerings, IEnumerable<Membership> memberships)
    {
        foreach (var course in courses)
        {
            _coursesById.TryAdd(course.Id, course);
        }

        foreach (var offering in offerings)
        {
            _offeringsById.TryAdd(offering.Id, offering);
        }

        foreach (var membership in memberships.Where(membership => membership.IsActive))
        {
            if (!_activeOfferingsByStudent.TryGetValue(membership.StudentId, out var offeringIds))
            {
                offeringIds = new HashSet<Guid>();
                _activeOfferingsByStudent[membership.StudentId] = offeringIds;
            }

            offeringIds.Add(membership.OfferingId);
        }
    }

    /// <remarks>Čitanje iz memorije je trenutno, pa se otkazivanje ne provjerava.</remarks>
    public Task<IReadOnlyList<EnrolledOfferingDto>> ListActiveForStudentAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        if (!_activeOfferingsByStudent.TryGetValue(studentId, out var offeringIds))
        {
            return Task.FromResult<IReadOnlyList<EnrolledOfferingDto>>(Array.Empty<EnrolledOfferingDto>());
        }

        var result = new List<EnrolledOfferingDto>();
        foreach (var offeringId in offeringIds)
        {
            if (!_offeringsById.TryGetValue(offeringId, out var offering))
            {
                continue;
            }
            if (!_coursesById.TryGetValue(offering.CourseId, out var course))
            {
                continue;
            }

            result.Add(new EnrolledOfferingDto(offering.Id, course.Name, offering.AcademicYear));
        }

        return Task.FromResult<IReadOnlyList<EnrolledOfferingDto>>(result);
    }
}
