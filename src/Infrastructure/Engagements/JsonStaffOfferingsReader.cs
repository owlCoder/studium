using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Engagements;
using Domain.Offerings;
using Domain.Staff;

namespace Infrastructure.Engagements;



public sealed class JsonStaffOfferingsReader : IStaffOfferingsReader
{

    private readonly string _path;


    public JsonStaffOfferingsReader(string path)
    {
        _path = path;
    }

    public Task<IReadOnlyList<TeachingOfferingDto>> ListActiveForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var content = StaffOfferingsJsonFile.Read(_path);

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

        var activeAssignments = content.Assignments
            .Select(ToAssignment)
            .Where(assignment => assignment.UserId == userId && assignment.IsActive && assignment.Validate().IsSuccess);

        var result = new List<TeachingOfferingDto>();
        foreach (var assignment in activeAssignments)
        {
            if (offerings.TryGetValue(assignment.OfferingId, out var offering) && courseNames.TryGetValue(offering.CourseId, out var courseName))
            {
                result.Add(new TeachingOfferingDto(offering.Id, courseName, offering.AcademicYear, assignment.Responsibility));
            }
        }

        return Task.FromResult<IReadOnlyList<TeachingOfferingDto>>(result);
    }

    private static TeachingAssignment ToAssignment(StaffOfferingsJsonFile.AssignmentRow row)
    {
        var responsibility = Enum.TryParse<Responsibility>(row.Responsibility, out var parsed) ? parsed : Responsibility.Unknown;
        return new TeachingAssignment(row.Id, row.OfferingId, row.UserId, responsibility, row.RemovedBy, row.RemovedAt);

    }

}


