using Application.Enrollments;
using Domain.Enrollments;
using Domain.Offerings;

namespace Infrastructure.Enrollments;

/// <summary>
/// US-7.1: izvođenja studenta iz JSON fajla (trajno skladište).
/// ako se isti ID pojavi dvaput, važi prvi zapis
/// </summary>
public sealed class JsonStudentOfferingsReader : IStudentOfferingsReader
{
    private readonly string _path;

    public JsonStudentOfferingsReader(string path)
    {
        _path = path;
    }

    public Task<IReadOnlyList<EnrolledOfferingDto>> ListActiveForStudentAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var content = StudentOfferingsJsonFile.Read(_path);

        var courseNames = new Dictionary<Guid, string>();
        foreach (var course in content.Courses.Where(course => course.Id != Guid.Empty && !string.IsNullOrWhiteSpace(course.Name)))
        {
            courseNames.TryAdd(course.Id, course.Name);
        }

        var offerings = new Dictionary<Guid, Offering>();
        foreach (var offering in content.Offerings.Select(row => new Offering(row.Id, row.CourseId, row.AcademicYear)).Where(offering => offering.Validate().IsSuccess))
        {
            offerings.TryAdd(offering.Id, offering);
        }

        var activeOfferingIds = content.Memberships
            .Select(ToMembership)
            .Where(membership => membership.StudentId == studentId && membership.IsActive && membership.Validate().IsSuccess)
            .Select(membership => membership.OfferingId)
            .Distinct();

        var result = new List<EnrolledOfferingDto>();
        foreach (var offeringId in activeOfferingIds)
        {
            if (offerings.TryGetValue(offeringId, out var offering) && courseNames.TryGetValue(offering.CourseId, out var courseName))
            {
                result.Add(new EnrolledOfferingDto(offering.Id, courseName, offering.AcademicYear));
            }
        }

        return Task.FromResult<IReadOnlyList<EnrolledOfferingDto>>(result);
    }

    private static Membership ToMembership(StudentOfferingsJsonFile.MembershipRow row)
    {
        var status = Enum.TryParse<MembershipStatus>(row.Status, out var parsed) ? parsed : default;
        return new Membership(row.Id, row.StudentId, row.OfferingId, status);
    }
}
