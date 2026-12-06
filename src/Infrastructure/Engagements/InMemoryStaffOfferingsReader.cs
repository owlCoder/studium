using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Engagements;
using Domain.Courses;
using Domain.Offerings;
using Domain.Staff;

namespace Infrastructure.Engagements;

/// <summary>
/// US-7.2: memorijski adapter za angažovanja. Neispravna angažovanja (domenska provera Validate)
/// se preskaču, isto kao neispravni zapisi u čitaču upisa.
/// </summary>
public sealed class InMemoryStaffOfferingsReader : IStaffOfferingsReader
{
    private readonly Dictionary<Guid, List<TeachingAssignment>> _activeAssignmentsByUser = new();
    private readonly Dictionary<Guid, Offering> _offeringsById = new();
    private readonly Dictionary<Guid, Course> _coursesById = new();

    public InMemoryStaffOfferingsReader(IEnumerable<Course> courses, IEnumerable<Offering> offerings, IEnumerable<TeachingAssignment> assignments)
    {
        foreach (var course in courses)
            _coursesById.TryAdd(course.Id, course);

        foreach (var offering in offerings)
            _offeringsById.TryAdd(offering.Id, offering);

        foreach (var assignment in assignments.Where(assignment => assignment.IsActive && assignment.Validate().IsSuccess))
        {
            if (!_activeAssignmentsByUser.TryGetValue(assignment.UserId, out var userAssignments))
            {
                userAssignments = new List<TeachingAssignment>();
                _activeAssignmentsByUser[assignment.UserId] = userAssignments;
            }

            userAssignments.Add(assignment);
        }
    }

    
    public Task<IReadOnlyList<TeachingOfferingDto>> ListActiveForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (!_activeAssignmentsByUser.TryGetValue(userId, out var assignments))
            return Task.FromResult<IReadOnlyList<TeachingOfferingDto>>(Array.Empty<TeachingOfferingDto>());

        var result = new List<TeachingOfferingDto>();
        foreach (var assignment in assignments)
        {
           if (!_offeringsById.TryGetValue(assignment.OfferingId, out var offering) || !_coursesById.TryGetValue(offering.CourseId, out var course))
                continue;

            result.Add(new TeachingOfferingDto(offering.Id, course.Name, offering.AcademicYear, assignment.Responsibility));
        }

        return Task.FromResult<IReadOnlyList<TeachingOfferingDto>>(result);


    }
}
