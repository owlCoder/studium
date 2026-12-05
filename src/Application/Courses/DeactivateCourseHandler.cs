using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Courses;

public sealed class DeactivateCourseHandler
{
    private readonly ICourseStatusRepository _courses;

    public DeactivateCourseHandler(ICourseStatusRepository courses)
    {
        _courses = courses;
    }

    public async Task<DeactivateCourseResult> HandleAsync(
        DeactivateCourseCommand command,
        CancellationToken cancellationToken = default)
    {
        // Provera unosa ide prva, kao u LoginHandler-u: neprihvatljiv zahtev ne dira skladište.
        if (!command.Confirmed)
        {
            return DeactivateCourseResult.ConfirmationRequired;
        }

        var course = await _courses.FindByIdAsync(command.CourseId, cancellationToken);

        if (course is null)
        {
            return DeactivateCourseResult.NotFound;
        }

        if (!course.IsActive)
        {
            return DeactivateCourseResult.AlreadyDeactivated;
        }

        course.Deactivate();
        await _courses.SaveAsync(course, cancellationToken);

        return DeactivateCourseResult.Deactivated;
    }
}
